using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Stagehand.Web.Endpoints;

[AllowAnonymous]
public sealed class Live : EndpointBaseSync.WithoutRequest.WithResult<IResult>
{
    [HttpGet("/health/live")]
    public override IResult Handle() => TypedResults.NoContent();
}
