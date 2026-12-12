using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Delivery;

[AllowAnonymous]
public sealed class StreamChanges(IServiceAccess access, IFlagStore flags) : EndpointBaseAsync
    .WithRequest<string>.WithResult<IResult>
{
    [HttpGet("/api/v1/environments/{stage}/events")]
    public override async Task<IResult> HandleAsync([FromRoute(Name = "stage")] string request, CancellationToken cancellationToken = default)
    {
        if (!AuthenticationHeaderValue.TryParse(HttpContext.Request.Headers.Authorization, out var authorization)
            || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(authorization.Parameter)
            || !await access.CanRead(request, authorization.Parameter, cancellationToken))
            return EndpointResult.Unauthorized(HttpContext);

        var revision = await flags.Revision(request, cancellationToken);
        if (revision is null)
            return Results.NotFound();

        HttpContext.Response.Headers.CacheControl = "no-cache, no-store";
        HttpContext.Response.Headers["X-Accel-Buffering"] = "no";
        return TypedResults.ServerSentEvents(Watch(request, authorization.Parameter, revision.Value, access, flags, cancellationToken));
    }

    private static async IAsyncEnumerable<SseItem<string>> Watch(string stage, string credential, long revision,
        IServiceAccess access, IFlagStore flags, [EnumeratorCancellation] CancellationToken ct)
    {
        yield return Changed(revision);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        var lastSent = DateTimeOffset.UtcNow;
        while (await timer.WaitForNextTickAsync(ct))
        {
            if (!await access.CanRead(stage, credential, ct))
                yield break;

            var current = await flags.Revision(stage, ct);
            if (current is null)
                yield break;
            if (current != revision)
            {
                revision = current.Value;
                lastSent = DateTimeOffset.UtcNow;
                yield return Changed(revision);
            }
            else if (DateTimeOffset.UtcNow - lastSent >= TimeSpan.FromSeconds(15))
            {
                lastSent = DateTimeOffset.UtcNow;
                yield return new SseItem<string>("", "heartbeat");
            }
        }
    }

    private static SseItem<string> Changed(long revision) =>
        new(revision.ToString(System.Globalization.CultureInfo.InvariantCulture), "flags-changed");
}
