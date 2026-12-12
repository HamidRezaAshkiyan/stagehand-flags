using System.Net.Http.Headers;
using FlagSwitch.Core;
using FlagSwitch.Core.Access;
using FlagSwitch.Core.Delivery;
using FlagSwitch.Core.Flags;
using Microsoft.Net.Http.Headers;

namespace FlagSwitch.Web;

public static class FlagApi
{
    public static void MapFlagApi(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin").RequireAuthorization(AccessPolicies.AdminApi);
        admin.MapGet("/flags", async (ManageFlags flags, CancellationToken ct) => await flags.Grid(ct));
        admin.MapPost("/flags", async (FlagRequest input, ManageFlags flags, CancellationToken ct) =>
            ToHttp(await flags.Create(input.Key, input.Description, ct), StatusCodes.Status201Created));
        admin.MapPatch("/flags/{key}", async (string key, DescriptionRequest input, ManageFlags flags,
            CancellationToken ct) => ToHttp(await flags.Edit(key, input.Description, ct)));
        admin.MapGet("/environments", async (ManageFlags flags, CancellationToken ct) => (await flags.Grid(ct)).Stages);
        admin.MapPost("/environments", async (StageRequest input, ManageFlags flags, CancellationToken ct) =>
            ToHttp(await flags.CreateStage(input.Key, ct), StatusCodes.Status201Created));
        admin.MapPut("/environments/{stage}/flags/{key}", async (string stage, string key,
            ValueRequest input, ManageFlags flags, CancellationToken ct) =>
            input.Enabled is bool enabled ? ToHttp(await flags.Set(stage, key, enabled, ct))
                : Results.Problem("Provide an enabled value.", statusCode: 400));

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

        app.MapGet("/api/v1/environments/{stage}/flags", ReadSnapshot);
    }

    private static async Task<IResult> ReadSnapshot(string stage, HttpContext http,
        DeliverFlags delivery, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "private, no-cache";
        if (!AuthenticationHeaderValue.TryParse(http.Request.Headers.Authorization, out var auth)
            || !string.Equals(auth.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(auth.Parameter))
            return Unauthorized(http);

        var result = await delivery.Read(stage, auth.Parameter, ct);
        if (result.Error?.Kind == ErrorKind.Unauthorized)
            return Unauthorized(http);
        if (!result.Succeeded)
            return ToHttp(result);

        var etag = new Microsoft.Net.Http.Headers.EntityTagHeaderValue($"\"{result.Value.Revision}\"");
        http.Response.GetTypedHeaders().ETag = etag;
        if (http.Request.GetTypedHeaders().IfNoneMatch.Any(tag =>
            tag == Microsoft.Net.Http.Headers.EntityTagHeaderValue.Any || tag.Compare(etag, useStrongComparison: false)))
            return Results.StatusCode(StatusCodes.Status304NotModified);

        return Results.Ok(result.Value);
    }

    private static IResult Unauthorized(HttpContext http)
    {
        http.Response.Headers.WWWAuthenticate = "Bearer";
        return Results.Unauthorized();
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

    private sealed record FlagRequest(string? Key, string? Description);
    private sealed record DescriptionRequest(string? Description);
    private sealed record StageRequest(string? Key);
    private sealed record ValueRequest(bool? Enabled);
    private sealed record KeyRequest(string? Name);
}
