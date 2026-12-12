using Stagehand.Core;

namespace Stagehand.Web.Endpoints;

internal static class EndpointResult
{
    public static IResult Unauthorized(HttpContext http)
    {
        http.Response.Headers.WWWAuthenticate = "Bearer";
        return Results.Unauthorized();
    }

    public static IResult From<T>(Result<T> result, int status = 200) =>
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
}
