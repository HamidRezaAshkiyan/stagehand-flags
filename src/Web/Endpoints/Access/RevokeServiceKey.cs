using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;

namespace Stagehand.Web.Endpoints.Access;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class RevokeServiceKey(IServiceKeys keys) : EndpointBaseAsync
    .WithRequest<RevokeServiceKeyRequest>.WithResult<IResult>
{
    [HttpDelete("/api/admin/environments/{stage}/keys/{id:guid}")]
    public override async Task<IResult> HandleAsync(RevokeServiceKeyRequest request, CancellationToken cancellationToken = default)
        => EndpointResult.From(await keys.Revoke(request.Stage, request.Id, cancellationToken));
}
