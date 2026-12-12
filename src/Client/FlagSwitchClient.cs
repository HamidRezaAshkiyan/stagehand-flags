using System.Net.ServerSentEvents;
using System.Threading.Channels;
using System.Collections.Frozen;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;

namespace FlagSwitch.Client;

public sealed class FlagSwitchOptions
{
    public Uri? BaseAddress { get; set; }
    public string Environment { get; set; } = "";
    public string ServiceKey { get; set; } = "";
    public bool UseServerSentEvents { get; set; }
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(30);
}

public static class FlagSwitchRegistration
{
    internal const string HttpClientName = "FlagSwitch";

    public static IServiceCollection AddFlagSwitch(this IServiceCollection services, IConfigurationSection configuration)
    {
        services.AddOptions<FlagSwitchOptions>()
            .Bind(configuration)
            .Validate(options => options.BaseAddress is { IsAbsoluteUri: true } address &&
                address.Scheme is ("http" or "https") &&
                string.IsNullOrEmpty(address.UserInfo) && string.IsNullOrEmpty(address.Query) &&
                string.IsNullOrEmpty(address.Fragment) &&
                !string.IsNullOrWhiteSpace(options.Environment) &&
                !string.IsNullOrWhiteSpace(options.ServiceKey) &&
                !options.ServiceKey.Any(char.IsWhiteSpace) &&
                options.RefreshInterval >= TimeSpan.FromSeconds(1) &&
                options.RefreshInterval <= TimeSpan.FromHours(1), "Invalid FlagSwitch client configuration.")
            .ValidateOnStart();

        services.AddHttpClient(HttpClientName, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<FlagSwitchOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseAddress!.AbsoluteUri.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(5);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

        services.AddFeatureManagement();
        services.AddSingleton<SnapshotCache>();
        services.AddSingleton(sp =>
        {
            var provider = new ConfigurationFeatureDefinitionProvider(
                sp.GetRequiredService<IConfiguration>(),
                sp.GetRequiredService<IOptions<ConfigurationFeatureDefinitionProviderOptions>>().Value)
            {
                Logger = sp.GetRequiredService<ILogger<ConfigurationFeatureDefinitionProvider>>()
            };
            return provider;
        });
        services.Replace(ServiceDescriptor.Singleton<IFeatureDefinitionProvider, RemoteDefinitions>());
        services.AddHostedService<SnapshotRefresh>();
        return services;
    }
}

internal sealed class SnapshotCache
{
    private FrozenDictionary<string, bool> flags = FrozenDictionary<string, bool>.Empty;

    public FrozenDictionary<string, bool> Flags => Volatile.Read(ref flags);

    public void Replace(Dictionary<string, bool> snapshot) =>
        Volatile.Write(ref flags, snapshot.ToFrozenDictionary(StringComparer.Ordinal));
}

internal sealed class RemoteDefinitions(SnapshotCache cache, ConfigurationFeatureDefinitionProvider local)
    : IFeatureDefinitionProvider
{
    public async Task<FeatureDefinition> GetFeatureDefinitionAsync(string featureName) =>
        cache.Flags.TryGetValue(featureName, out var enabled)
            ? Definition(featureName, enabled)
            : await local.GetFeatureDefinitionAsync(featureName);

    public async IAsyncEnumerable<FeatureDefinition> GetAllFeatureDefinitionsAsync()
    {
        var flags = cache.Flags;
        foreach (var (key, enabled) in flags)
            yield return Definition(key, enabled);

        await foreach (var definition in local.GetAllFeatureDefinitionsAsync())
        {
            if (!flags.ContainsKey(definition.Name))
                yield return definition;
        }
    }

    private static FeatureDefinition Definition(string name, bool enabled) => new()
    {
        Name = name,
        EnabledFor = enabled ? [new FeatureFilterConfiguration { Name = "AlwaysOn" }] : []
    };
}

internal sealed class SnapshotRefresh(IHttpClientFactory clients, IOptions<FlagSwitchOptions> settings,
    SnapshotCache cache, ILogger<SnapshotRefresh> logger) : BackgroundService
{
    private EntityTagHeaderValue? etag;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = settings.Value;
        var path = $"api/v1/environments/{Uri.EscapeDataString(options.Environment)}";
        var signals = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropWrite
        });
        signals.Writer.TryWrite(true);

        await Task.WhenAll(
            Poll(options.RefreshInterval, signals.Writer, stoppingToken),
            options.UseServerSentEvents
                ? Listen(path + "/events", options.ServiceKey, signals.Writer, stoppingToken)
                : Task.CompletedTask,
            RefreshOnSignal(path + "/flags", options.ServiceKey, signals.Reader, stoppingToken));
    }

    private static async Task Poll(TimeSpan interval, ChannelWriter<bool> signals, CancellationToken ct)
    {
        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(ct))
            signals.TryWrite(true);
    }

    private async Task RefreshOnSignal(string path, string credential, ChannelReader<bool> signals, CancellationToken ct)
    {
        await foreach (var _ in signals.ReadAllAsync(ct))
            await Refresh(path, credential, ct);
    }

    private async Task Listen(string path, string credential, ChannelWriter<bool> signals, CancellationToken ct)
    {
        var backoff = TimeSpan.FromSeconds(1);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var client = clients.CreateClient(FlagSwitchRegistration.HttpClientName);
                using var request = new HttpRequestMessage(HttpMethod.Get, path);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
                request.Headers.Accept.ParseAdd("text/event-stream");
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentType?.MediaType != "text/event-stream")
                    throw new HttpRequestException("Expected an event stream.");

                signals.TryWrite(true);
                using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
                await using var events = SseParser.Create(stream).EnumerateAsync(idle.Token).GetAsyncEnumerator();
                while (true)
                {
                    idle.CancelAfter(TimeSpan.FromSeconds(40));
                    if (!await events.MoveNextAsync())
                        break;
                    idle.CancelAfter(Timeout.InfiniteTimeSpan);
                    backoff = TimeSpan.FromSeconds(1);
                    if (events.Current.EventType == "flags-changed")
                        signals.TryWrite(true);
                }
            }
            catch (Exception error) when (!ct.IsCancellationRequested &&
                error is HttpRequestException or IOException or OperationCanceledException or ObjectDisposedException)
            {
                logger.LogDebug("Flag Switch SSE interrupted ({ErrorType}).", error.GetType().Name);
            }

            await Task.Delay(backoff, ct);
            backoff = TimeSpan.FromSeconds(Math.Min(30, backoff.TotalSeconds * 2));
        }
    }

    private async Task Refresh(string path, string credential, CancellationToken ct)
    {
        try
        {
            using var client = clients.CreateClient(FlagSwitchRegistration.HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
            if (etag is not null)
                request.Headers.IfNoneMatch.Add(etag);

            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotModified)
                return;

            response.EnsureSuccessStatusCode();
            var snapshot = await response.Content.ReadFromJsonAsync<SnapshotResponse>(cancellationToken: ct);
            if (snapshot?.Flags is null)
                throw new System.Text.Json.JsonException("The response did not contain flags.");

            cache.Replace(snapshot.Flags);
            etag = response.Headers.ETag;
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            error is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or NotSupportedException)
        {
            logger.LogWarning("Flag Switch refresh failed ({ErrorType}, HTTP {StatusCode}).",
                error.GetType().Name, (error as HttpRequestException)?.StatusCode);
        }
    }

    private sealed record SnapshotResponse(Dictionary<string, bool> Flags);
}
