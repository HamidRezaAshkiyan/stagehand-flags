using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;

namespace Stagehand.Web.Endpoints.Access;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class IssueServiceKey(IServiceKeys keys) : EndpointBaseAsync
    .WithRequest<IssueServiceKeyRequest>.WithResult<IResult>
{
    [HttpPost("/api/admin/environments/{stage}/keys")]
    public override async Task<IResult> HandleAsync(IssueServiceKeyRequest request, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        return EndpointResult.From(await keys.Issue(request.Stage, request.Input.Name, cancellationToken), 201);
    }
}
