using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;

namespace FlagSwitch.Modules.FeatureFlags;

public static partial class FlagApi
{
    private static async Task<IResult> StreamChanges(string stage, HttpContext http, IServiceAccess access,
        IFlagStore flags, CancellationToken ct)
    {
        if (!AuthenticationHeaderValue.TryParse(http.Request.Headers.Authorization, out var authorization)
            || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(authorization.Parameter)
            || !await access.CanRead(stage, authorization.Parameter, ct))
            return Unauthorized(http);

        var revision = await flags.Revision(stage, ct);
        if (revision is null)
            return Results.NotFound();

        http.Response.Headers.CacheControl = "no-cache, no-store";
        http.Response.Headers["X-Accel-Buffering"] = "no";
        return TypedResults.ServerSentEvents(Watch(stage, authorization.Parameter, revision.Value, access, flags, ct));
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
