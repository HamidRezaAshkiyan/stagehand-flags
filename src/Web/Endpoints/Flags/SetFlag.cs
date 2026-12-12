using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Flags;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class SetFlag(IManageFlags flags) : EndpointBaseAsync
    .WithRequest<SetFlagRequest>.WithResult<IResult>
{
    [HttpPut("/api/admin/environments/{stage}/flags/{key}")]
    public override async Task<IResult> HandleAsync(SetFlagRequest request, CancellationToken cancellationToken = default)
        => request.Input.Enabled is bool enabled
            ? EndpointResult.From(await flags.Set(request.Stage, request.Key, enabled, cancellationToken))
            : Results.Problem("Provide an enabled value.", statusCode: 400);
}
