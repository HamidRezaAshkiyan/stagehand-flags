using Stagehand.Core;
using Stagehand.Core.Flags;

namespace Stagehand.UseCases.Flags;

public interface IFlagStore
{
    Task<FlagGrid> Grid(CancellationToken ct);
    Task<Result<Flag>> Create(Flag flag, CancellationToken ct);
    Task<Result<Flag>> Edit(Flag flag, CancellationToken ct);
    Task<Result<Stage>> Create(Stage stage, CancellationToken ct);
    Task<Result<FlagValue>> Set(FlagValue value, CancellationToken ct);
    Task<long?> Revision(string stage, CancellationToken ct);
    Task<Result<Snapshot>> Read(string stage, CancellationToken ct);
}
