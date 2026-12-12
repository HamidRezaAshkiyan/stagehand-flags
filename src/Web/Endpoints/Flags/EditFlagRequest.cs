using Microsoft.AspNetCore.Mvc;

namespace Stagehand.Web.Endpoints.Flags;

public sealed class EditFlagRequest
{
    [FromRoute] public string Key { get; init; } = "";
    [FromBody] public DescriptionRequest Input { get; init; } = null!;
}
