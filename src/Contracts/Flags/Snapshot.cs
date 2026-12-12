namespace FlagSwitch.Core.Flags;

public sealed record Snapshot(long Revision, Dictionary<string, bool> Flags);
