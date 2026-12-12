using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FlagSwitch.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.FeatureManagement;

namespace FlagSwitch.Tests;

public sealed class ClientTests
{
    [Fact]
    public async Task Uses_local_fallback_and_preserves_remote_values_through_304_and_failure()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["FlagSwitch:BaseAddress"] = "https://flags.example/",
            ["FlagSwitch:Environment"] = "production",
            ["FlagSwitch:ServiceKey"] = "test-key",
            ["FlagSwitch:RefreshInterval"] = "00:00:01",
            ["FeatureManagement:NewCheckout"] = "true",
            ["FeatureManagement:LocalOnly"] = "true"
        });

        using var remote = new ScriptedRemote();
        builder.Services.AddFlagSwitch(builder.Configuration.GetSection("FlagSwitch"));
        builder.Services.AddSingleton<IHttpClientFactory>(remote);
        using var host = builder.Build();
        var features = host.Services.GetRequiredService<IFeatureManager>();

        Assert.True(await features.IsEnabledAsync("NewCheckout"));
        await host.StartAsync();
        try
        {
            await remote.Checkpoint.WaitAsync(TimeSpan.FromSeconds(15));

            Assert.False(await features.IsEnabledAsync("NewCheckout"));
            Assert.True(await features.IsEnabledAsync("RemoteOnly"));
            Assert.True(await features.IsEnabledAsync("LocalOnly"));

            var names = new List<string>();
            await foreach (var name in features.GetFeatureNamesAsync())
                names.Add(name);
            Assert.Equal(new[] { "LocalOnly", "NewCheckout", "RemoteOnly" }, names.Order());
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public async Task Refreshes_from_sse_before_the_polling_interval()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["FlagSwitch:BaseAddress"] = "https://flags.example/",
            ["FlagSwitch:Environment"] = "production",
            ["FlagSwitch:ServiceKey"] = "test-key",
            ["FlagSwitch:RefreshInterval"] = "00:30:00",
            ["FlagSwitch:UseServerSentEvents"] = "true"
        });

        using var remote = new PushRemote();
        builder.Services.AddFlagSwitch(builder.Configuration.GetSection("FlagSwitch"));
        builder.Services.AddSingleton<IHttpClientFactory>(remote);
        using var host = builder.Build();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await host.StartAsync(deadline.Token);
        try
        {
            var features = host.Services.GetRequiredService<IFeatureManager>();
            while (!await features.IsEnabledAsync("NewCheckout"))
                await Task.Delay(20, deadline.Token);
        }
        finally
        {
            await host.StopAsync();
        }
    }

    private sealed class PushRemote : HttpMessageHandler, IHttpClientFactory
    {
        private readonly TaskCompletionSource initialSnapshot = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int snapshots;

        public HttpClient CreateClient(string name) =>
            new(this, disposeHandler: false) { BaseAddress = new Uri("https://flags.example/") };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("Bearer test-key", request.Headers.Authorization?.ToString());
            if (request.RequestUri?.AbsolutePath == "/api/v1/environments/production/events")
            {
                await initialSnapshot.Task.WaitAsync(ct);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("event: flags-changed\ndata: 2\n\n",
                        System.Text.Encoding.UTF8, "text/event-stream")
                };
            }

            Assert.Equal("/api/v1/environments/production/flags", request.RequestUri?.AbsolutePath);
            var count = Interlocked.Increment(ref snapshots);
            if (count == 1)
                initialSnapshot.TrySetResult();

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { flags = new Dictionary<string, bool> { ["NewCheckout"] = count > 1 } })
            };
        }
    }

    private sealed class ScriptedRemote : HttpMessageHandler, IHttpClientFactory
    {
        private readonly TaskCompletionSource checkpoint = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int requests;

        public Task Checkpoint => checkpoint.Task;

        public HttpClient CreateClient(string name) =>
            new(this, disposeHandler: false) { BaseAddress = new Uri("https://flags.example/") };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            try
            {
                return Task.FromResult(Respond(request));
            }
            catch (Exception error)
            {
                checkpoint.TrySetException(error);
                throw;
            }
        }

        private HttpResponseMessage Respond(HttpRequestMessage request)
        {
            Assert.Equal("/api/v1/environments/production/flags", request.RequestUri?.AbsolutePath);
            Assert.Equal("Bearer test-key", request.Headers.Authorization?.ToString());

            var index = Interlocked.Increment(ref requests);
            if (index == 1)
            {
                Assert.Empty(request.Headers.IfNoneMatch);
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { flags = new Dictionary<string, bool> { ["NewCheckout"] = false, ["RemoteOnly"] = true } })
                };
                response.Headers.ETag = new EntityTagHeaderValue("\"7\"");
                return response;
            }

            Assert.Equal("\"7\"", Assert.Single(request.Headers.IfNoneMatch).Tag);
            if (index >= 4)
                checkpoint.TrySetResult();

            return new HttpResponseMessage(index == 2 ? HttpStatusCode.NotModified
                : HttpStatusCode.ServiceUnavailable);
        }
    }
}
