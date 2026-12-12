using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;
using Stagehand.UseCases.Flags;

namespace Stagehand.Web.Endpoints.Flags;

[Authorize(Policy = AccessPolicies.AdminApi)]
public sealed class EditFlag(IManageFlags flags) : EndpointBaseAsync
    .WithRequest<EditFlagRequest>.WithResult<IResult>
{
    [HttpPatch("/api/admin/flags/{key}")]
    public override async Task<IResult> HandleAsync(EditFlagRequest request, CancellationToken cancellationToken = default)
        => EndpointResult.From(await flags.Edit(request.Key, request.Input.Description, cancellationToken));
}
