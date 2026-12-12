using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FlagSwitch.Tests;

internal sealed class ScriptedRemote : HttpMessageHandler, IHttpClientFactory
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
