using System.Text.RegularExpressions;

namespace FlagSwitch.Core.Flags;

public sealed record Flag(string Key, string? Description);
public sealed record Stage(string Key);
public sealed record FlagValue(string StageKey, string FlagKey, bool Enabled);
public sealed record Snapshot(long Revision, Dictionary<string, bool> Flags);
public sealed record FlagGrid(Flag[] Flags, Stage[] Stages, FlagValue[] Values);

public interface IFlagStore
{
    Task<FlagGrid> Grid(CancellationToken ct);
    Task<Result<Flag>> Create(Flag flag, CancellationToken ct);
    Task<Result<Flag>> Edit(Flag flag, CancellationToken ct);
    Task<Result<Stage>> Create(Stage stage, CancellationToken ct);
    Task<Result<FlagValue>> Set(FlagValue value, CancellationToken ct);
    Task<Result<Snapshot>> Read(string stage, CancellationToken ct);
}

public sealed class ManageFlags(IFlagStore store)
{
    public Task<FlagGrid> Grid(CancellationToken ct) => store.Grid(ct);

    public Task<Result<Flag>> Create(string? key, string? description, CancellationToken ct) =>
        SaveFlag(key, description, store.Create, ct);

    public Task<Result<Flag>> Edit(string key, string? description, CancellationToken ct) =>
        SaveFlag(key, description, store.Edit, ct);

    public Task<Result<Stage>> CreateStage(string? key, CancellationToken ct) =>
        IsStageKey(key)
            ? store.Create(new Stage(key!), ct)
            : Task.FromResult(Result<Stage>.Fail(ErrorKind.Invalid, "Use 1–63 lowercase letters, digits or hyphens for the environment key. Start with a letter or digit."));

    public Task<Result<FlagValue>> Set(string stage, string flag, bool enabled, CancellationToken ct) =>
        IsStageKey(stage) && IsFlagKey(flag)
            ? store.Set(new(stage, flag, enabled), ct)
            : Task.FromResult(Result<FlagValue>.Fail(ErrorKind.Invalid, "Provide valid environment and flag keys."));

    private static Task<Result<Flag>> SaveFlag(string? key, string? description,
        Func<Flag, CancellationToken, Task<Result<Flag>>> save, CancellationToken ct) =>
        IsFlagKey(key)
            && (description?.Length ?? 0) <= 500
            ? save(new Flag(key!, description?.Trim()), ct)
            : Task.FromResult(Result<Flag>.Fail(ErrorKind.Invalid,
                "Use 1–100 letters, digits, underscores, dots or hyphens for the flag key. Start with a letter or digit. Use up to 500 characters for the description."));

    private static bool IsStageKey(string? key) =>
        key is not null && Regex.IsMatch(key, @"\A[a-z0-9][a-z0-9-]{0,62}\z");

    private static bool IsFlagKey(string? key) =>
        key is not null && Regex.IsMatch(key, @"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,99}\z");
}
