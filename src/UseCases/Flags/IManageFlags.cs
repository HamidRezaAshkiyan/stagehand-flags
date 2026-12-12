using Stagehand.Core;
using Stagehand.Core.Flags;

namespace Stagehand.UseCases.Flags;

public interface IManageFlags
{
    Task<FlagGrid> Grid(CancellationToken ct);
    Task<Result<Flag>> Create(string? key, string? description, CancellationToken ct);
    Task<Result<Flag>> Edit(string key, string? description, CancellationToken ct);
    Task<Result<Stage>> CreateStage(string? key, CancellationToken ct);
    Task<Result<FlagValue>> Set(string stage, string flag, bool enabled, CancellationToken ct);
}
