using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FlagSwitch.Core;
using FlagSwitch.Core.Access;
using FlagSwitch.Core.Delivery;
using FlagSwitch.Core.Flags;
using FlagSwitch.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FlagSwitch.Tests;

public sealed class DeliveryTests
{
    [Theory]
    [InlineData("staging", null)]
    [InlineData("staging", "invalid")]
    [InlineData("production", "staging-key")]
    public async Task Rejects_unauthorized_reads_even_with_a_matching_etag(string stage, string? credential)
    {
        await using var app = await StartApi(new TestFlagStore());
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/environments/{stage}/flags");
        if (credential is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue("\"7\""));

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.ETag);
    }

    [Fact]
    public async Task Returns_the_snapshot_and_honors_conditional_requests()
    {
        var store = new TestFlagStore
        {
            OnRead = stage =>
            {
                Assert.Equal("staging", stage);
                return Result<Snapshot>.Ok(new Snapshot(7, new() { ["Checkout"] = false }));
            }
        };

        await using var app = await StartApi(store);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "staging-key");
        using var response = await client.GetAsync("/api/v1/environments/staging/flags");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var snapshot = Assert.IsType<Snapshot>(await response.Content.ReadFromJsonAsync<Snapshot>());
        Assert.False(snapshot.Flags["Checkout"]);
        Assert.Equal(7, snapshot.Revision);
        Assert.Equal("\"7\"", response.Headers.ETag?.Tag);

        client.DefaultRequestHeaders.IfNoneMatch.Add(new EntityTagHeaderValue("\"7\""));
        using var unchanged = await client.GetAsync("/api/v1/environments/staging/flags");
        Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        Assert.Empty(await unchanged.Content.ReadAsByteArrayAsync());
    }

    private static async Task<WebApplication> StartApi(IFlagStore store)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton(store);
        builder.Services.AddSingleton<IServiceAccess, TestAccess>();
        builder.Services.AddScoped<DeliverFlags>();
        builder.Services.AddScoped<ManageFlags>();
        builder.Services.AddSingleton<IServiceKeys, UnusedServiceKeys>();
        var app = builder.Build();
        app.MapFlagApi();
        await app.StartAsync();
        return app;
    }

    private sealed class TestAccess : IServiceAccess
    {
        public Task<bool> CanRead(string environment, string credential, CancellationToken ct) =>
            Task.FromResult(environment == "staging" && credential == "staging-key");
    }

    private sealed class UnusedServiceKeys : IServiceKeys
    {
        public Task<Result<KeyInfo[]>> List(string environment, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result<IssuedKey>> Issue(string environment, string? name, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result<KeyInfo>> Revoke(string environment, Guid id, CancellationToken ct) => throw new NotSupportedException();
    }
}
