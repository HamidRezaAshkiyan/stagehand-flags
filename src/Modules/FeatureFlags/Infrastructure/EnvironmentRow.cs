namespace FlagSwitch.Modules.FeatureFlags.Infrastructure;

public sealed class EnvironmentRow
{
    public required string Key { get; init; }
    public long Revision { get; set; }
}
