using Microsoft.AspNetCore.Mvc;

namespace Stagehand.Web.Endpoints.Access;

public sealed class RevokeServiceKeyRequest
{
    [FromRoute] public string Stage { get; init; } = "";
    [FromRoute] public Guid Id { get; init; }
}
