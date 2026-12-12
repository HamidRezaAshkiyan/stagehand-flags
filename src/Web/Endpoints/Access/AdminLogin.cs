using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stagehand.Core.Access;

namespace Stagehand.Web.Endpoints.Access;

[AllowAnonymous]
public sealed class AdminLogin(IAdminSession session) : EndpointBaseAsync
    .WithRequest<LoginRequest>.WithResult<IResult>
{
    [HttpPost("/api/admin/login")]
    public override async Task<IResult> HandleAsync([FromBody] LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            return Results.Unauthorized();

        return await session.SignIn(request.Username, request.Password)
            ? Results.Empty
            : Results.Unauthorized();
    }
}
