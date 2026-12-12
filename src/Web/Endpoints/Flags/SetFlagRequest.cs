using Microsoft.AspNetCore.Mvc;

namespace Stagehand.Web.Endpoints.Flags;

public sealed class SetFlagRequest
{
    [FromRoute] public string Stage { get; init; } = "";
    [FromRoute] public string Key { get; init; } = "";
    [FromBody] public ValueRequest Input { get; init; } = null!;
}
