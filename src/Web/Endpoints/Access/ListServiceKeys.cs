using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;

namespace Stagehand.Web.Endpoints.Access;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class ListServiceKeys(IServiceKeys keys) : EndpointBaseAsync
    .WithRequest<string>.WithResult<IResult>
{
    [HttpGet("/api/admin/environments/{stage}/keys")]
    public override async Task<IResult> HandleAsync([FromRoute(Name = "stage")] string request, CancellationToken cancellationToken = default)
        => EndpointResult.From(await keys.List(request, cancellationToken));
}
