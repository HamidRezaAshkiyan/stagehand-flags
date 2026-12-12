using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Flags;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class ListEnvironments(IManageFlags flags) : EndpointBaseAsync
    .WithoutRequest.WithResult<IResult>
{
    [HttpGet("/api/admin/environments")]
    public override async Task<IResult> HandleAsync(CancellationToken cancellationToken = default)
        => Results.Ok((await flags.Grid(cancellationToken)).Stages);
}
