using System.Net.Http.Headers;
using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.Core;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Delivery;

[AllowAnonymous]
public sealed class ReadSnapshot(DeliverFlags delivery) : EndpointBaseAsync
    .WithRequest<string>.WithResult<IResult>
{
    [HttpGet("/api/v1/environments/{stage}/flags")]
    public override async Task<IResult> HandleAsync([FromRoute(Name = "stage")] string request, CancellationToken cancellationToken = default)
    {
        HttpContext.Response.Headers.CacheControl = "private, no-cache";
        if (!AuthenticationHeaderValue.TryParse(HttpContext.Request.Headers.Authorization, out var auth)
            || !string.Equals(auth.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(auth.Parameter))
            return EndpointResult.Unauthorized(HttpContext);

        var result = await delivery.Read(request, auth.Parameter, cancellationToken);
        if (result.Error?.Kind == ErrorKind.Unauthorized)
            return EndpointResult.Unauthorized(HttpContext);
        if (!result.Succeeded)
            return EndpointResult.From(result);

        var etag = new Microsoft.Net.Http.Headers.EntityTagHeaderValue($"\"{result.Value.Revision}\"");
        HttpContext.Response.GetTypedHeaders().ETag = etag;
        if (HttpContext.Request.GetTypedHeaders().IfNoneMatch.Any(tag =>
            tag == Microsoft.Net.Http.Headers.EntityTagHeaderValue.Any || tag.Compare(etag, useStrongComparison: false)))
            return Results.StatusCode(StatusCodes.Status304NotModified);

        return Results.Ok(result.Value);
    }
}
