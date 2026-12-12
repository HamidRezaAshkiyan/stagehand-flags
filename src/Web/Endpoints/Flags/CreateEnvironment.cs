using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Flags;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class CreateEnvironment(IManageFlags flags) : EndpointBaseAsync
    .WithRequest<StageRequest>.WithResult<IResult>
{
    [HttpPost("/api/admin/environments")]
    public override async Task<IResult> HandleAsync([FromBody] StageRequest request, CancellationToken cancellationToken = default)
        => EndpointResult.From(await flags.CreateStage(request.Key, cancellationToken), 201);
}
