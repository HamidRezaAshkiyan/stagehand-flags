using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;

namespace Stagehand.Flags;

public static class StagehandRegistration
{
    internal const string HttpClientName = "Stagehand";

    public static IServiceCollection AddStagehand(this IServiceCollection services, IConfigurationSection configuration)
    {
        services.AddOptions<StagehandOptions>()
            .Bind(configuration)
            .Validate(options => options.BaseAddress is { IsAbsoluteUri: true } address &&
                address.Scheme is ("http" or "https") &&
                string.IsNullOrEmpty(address.UserInfo) && string.IsNullOrEmpty(address.Query) &&
                string.IsNullOrEmpty(address.Fragment) &&
                !string.IsNullOrWhiteSpace(options.Environment) &&
                !string.IsNullOrWhiteSpace(options.ServiceKey) &&
                !options.ServiceKey.Any(char.IsWhiteSpace) &&
                options.RefreshInterval >= TimeSpan.FromSeconds(1) &&
                options.RefreshInterval <= TimeSpan.FromHours(1), "Invalid Stagehand client configuration.")
            .ValidateOnStart();

        services.AddHttpClient(HttpClientName, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<StagehandOptions>>().Value;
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
