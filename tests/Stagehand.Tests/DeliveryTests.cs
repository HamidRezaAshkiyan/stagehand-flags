using Stagehand.UseCases.Flags;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Stagehand.Core;
using Stagehand.Core.Access;
using Stagehand.Core.Flags;
using Stagehand.Web.Endpoints.Delivery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Stagehand.Tests;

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

    [Fact]
    public async Task Streams_initial_and_changed_revisions_and_rejects_wrong_environment()
    {
        long revision = 7;
        var store = new TestFlagStore { OnRevision = _ => Interlocked.Read(ref revision) };
        await using var app = await StartApi(store);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "staging-key");
        using var denied = await client.GetAsync("/api/v1/environments/production/events");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var response = await client.GetAsync("/api/v1/environments/staging/events",
            HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
        await using var events = System.Net.ServerSentEvents.SseParser.Create(stream)
            .EnumerateAsync(deadline.Token).GetAsyncEnumerator();
        Assert.True(await events.MoveNextAsync());
        Assert.Equal("flags-changed", events.Current.EventType);
        Assert.Equal("7", events.Current.Data);

        Interlocked.Exchange(ref revision, 8);
        Assert.True(await events.MoveNextAsync());
        Assert.Equal("flags-changed", events.Current.EventType);
        Assert.Equal("8", events.Current.Data);
    }

    [Fact]
    public async Task Admin_toggle_binds_route_values_and_json_body()
    {
        var store = new TestFlagStore
        {
            OnSet = value =>
            {
                Assert.Equal(new FlagValue("staging", "Checkout", true), value);
                return Result<FlagValue>.Ok(value);
            }
        };

        await using var app = await StartApi(store);
        using var client = app.GetTestClient();
        using var response = await client.PutAsJsonAsync("/api/admin/environments/staging/flags/Checkout",
            new { enabled = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<WebApplication> StartApi(IFlagStore store)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AccessPolicies.AdminApi, policy => policy.RequireAssertion(_ => true));
        builder.Services.AddControllers().AddApplicationPart(typeof(ReadSnapshot).Assembly);
        builder.Services.AddSingleton(store);
        builder.Services.AddSingleton<IServiceAccess, TestAccess>();
        builder.Services.AddScoped<DeliverFlags>();
        builder.Services.AddScoped<IManageFlags, ManageFlags>();
        var app = builder.Build();
        app.MapControllers();
        await app.StartAsync();
        return app;
    }
}
