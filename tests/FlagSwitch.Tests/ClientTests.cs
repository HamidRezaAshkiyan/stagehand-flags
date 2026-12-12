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
}
