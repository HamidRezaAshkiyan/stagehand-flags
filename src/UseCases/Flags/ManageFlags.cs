using static Stagehand.Core.Flags.FlagKeys;
using Stagehand.Core;
using Stagehand.Core.Flags;

namespace Stagehand.UseCases.Flags;

public sealed class ManageFlags(IFlagStore store) : IManageFlags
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
}
