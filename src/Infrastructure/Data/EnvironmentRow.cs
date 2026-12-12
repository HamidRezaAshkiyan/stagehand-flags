namespace Stagehand.Infrastructure.Data;

public sealed class EnvironmentRow
{
    public required string Key { get; init; }
    public long Revision { get; set; }
}
