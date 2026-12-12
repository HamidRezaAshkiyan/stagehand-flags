using FlagSwitch.Core;
using FlagSwitch.Core.Flags;

namespace FlagSwitch.Tests;

internal sealed class TestFlagStore : IFlagStore
{
    public Func<Flag, Result<Flag>> OnCreate { get; init; } =
        _ => throw new InvalidOperationException("Unexpected flag creation.");

    public Func<string, Result<Snapshot>> OnRead { get; init; } =
        _ => throw new InvalidOperationException("Unexpected snapshot read.");

    public Task<Result<Flag>> Create(Flag flag, CancellationToken ct) => Task.FromResult(OnCreate(flag));
    public Task<Result<Snapshot>> Read(string stage, CancellationToken ct) => Task.FromResult(OnRead(stage));
    public Func<string, long?> OnRevision { get; init; } =
        _ => throw new InvalidOperationException("Unexpected revision read.");

    public Task<long?> Revision(string stage, CancellationToken ct) => Task.FromResult(OnRevision(stage));
    public Task<FlagGrid> Grid(CancellationToken ct) => throw new NotSupportedException();
    public Task<Result<Flag>> Edit(Flag flag, CancellationToken ct) => throw new NotSupportedException();
    public Task<Result<Stage>> Create(Stage stage, CancellationToken ct) => throw new NotSupportedException();
    public Task<Result<FlagValue>> Set(FlagValue value, CancellationToken ct) => throw new NotSupportedException();
}
