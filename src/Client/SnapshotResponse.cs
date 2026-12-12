namespace FlagSwitch.Client;

internal sealed record SnapshotResponse(Dictionary<string, bool> Flags);
