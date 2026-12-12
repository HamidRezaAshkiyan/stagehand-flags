namespace FlagSwitch.Core.Flags;

public sealed record Flag(string Key, string? Description);
public sealed record Stage(string Key);
public sealed record FlagValue(string StageKey, string FlagKey, bool Enabled);
public sealed record Snapshot(long Revision, Dictionary<string, bool> Flags);
public sealed record FlagGrid(Flag[] Flags, Stage[] Stages, FlagValue[] Values);

public interface IManageFlags
{
    Task<FlagGrid> Grid(CancellationToken ct);
    Task<Result<Flag>> Create(string? key, string? description, CancellationToken ct);
    Task<Result<Flag>> Edit(string key, string? description, CancellationToken ct);
    Task<Result<Stage>> CreateStage(string? key, CancellationToken ct);
    Task<Result<FlagValue>> Set(string stage, string flag, bool enabled, CancellationToken ct);
}

public interface IEnvironmentCatalog
{
    Task<bool> Exists(string environment, CancellationToken ct);
}
