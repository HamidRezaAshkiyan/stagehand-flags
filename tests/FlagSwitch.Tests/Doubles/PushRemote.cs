using System.Net;
using System.Net.Http.Json;

namespace FlagSwitch.Tests;

internal sealed class PushRemote : HttpMessageHandler, IHttpClientFactory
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
