using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Flags;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class CreateFlag(IManageFlags flags) : EndpointBaseAsync
    .WithRequest<FlagRequest>.WithResult<IResult>
{
    [HttpPost("/api/admin/flags")]
    public override async Task<IResult> HandleAsync([FromBody] FlagRequest request, CancellationToken cancellationToken = default)
        => EndpointResult.From(await flags.Create(request.Key, request.Description, cancellationToken), 201);
}
