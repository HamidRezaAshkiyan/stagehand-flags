using FlagSwitch.Core;
using FlagSwitch.Core.Access;

namespace FlagSwitch.Modules.Identity;

public static partial class BuiltInAccess
{
    public static void MapServiceKeyApi(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization(AccessPolicies.AdminApi);
        admin.MapGet("/environments/{stage}/keys", async (string stage, IServiceKeys keys,
            CancellationToken ct) => ToHttp(await keys.List(stage, ct)));
        admin.MapPost("/environments/{stage}/keys", async (string stage, KeyRequest input, IServiceKeys keys,
            HttpContext http, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return ToHttp(await keys.Issue(stage, input.Name, ct), StatusCodes.Status201Created);
        });
        admin.MapDelete("/environments/{stage}/keys/{id:guid}", async (string stage, Guid id, IServiceKeys keys,
            CancellationToken ct) => ToHttp(await keys.Revoke(stage, id, ct)));
    }

    private static IResult ToHttp<T>(Result<T> result, int status = 200) =>
        result.Error is { } error
            ? Results.Problem(error.Message, statusCode: error.Kind switch
            {
                ErrorKind.Invalid => 400,
                ErrorKind.Missing => 404,
                ErrorKind.Conflict => 409,
                ErrorKind.Unauthorized => 401,
                _ => 500
            })
            : Results.Json(result.Value, statusCode: status);

    private sealed record KeyRequest(string? Name);
}
