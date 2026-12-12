using Microsoft.AspNetCore.Mvc;

namespace Stagehand.Web.Endpoints.Access;

public sealed class IssueServiceKeyRequest
{
    [FromRoute] public string Stage { get; init; } = "";
    [FromBody] public KeyRequest Input { get; init; } = null!;
}
