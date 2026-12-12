using Stagehand.UseCases.Flags;
using Stagehand.Infrastructure.Data;
using Stagehand.Core;
using Stagehand.Core.Flags;
using Microsoft.EntityFrameworkCore;

namespace Stagehand.Infrastructure.Flags;

public sealed class FlagStore(Database db) : IFlagStore, IEnvironmentCatalog
{
    public Task<bool> Exists(string environment, CancellationToken ct) =>
        db.Environments.AnyAsync(row => row.Key == environment, ct);

    public async Task<FlagGrid> Grid(CancellationToken ct) => new(
        await db.Flags.AsNoTracking().OrderBy(flag => flag.Key).ToArrayAsync(ct),
        await db.Environments.OrderBy(stage => stage.Key).Select(stage => new Stage(stage.Key)).ToArrayAsync(ct),
        await db.Values.AsNoTracking().ToArrayAsync(ct));

    public Task<Result<Flag>> Create(Flag flag, CancellationToken ct) => Write(async () =>
    {
        if (await db.Flags.AnyAsync(row => row.Key == flag.Key, ct))
            return Result<Flag>.Fail(ErrorKind.Conflict, "That flag already exists.");

        db.Flags.Add(flag);
        await db.Environments.ExecuteUpdateAsync(setters =>
            setters.SetProperty(row => row.Revision, row => row.Revision + 1), ct);
        return Result<Flag>.Ok(flag);
    }, ct);

    public Task<Result<Flag>> Edit(Flag flag, CancellationToken ct) => Write(async () =>
    {
        var changed = await db.Flags.Where(row => row.Key == flag.Key)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Description, flag.Description), ct);
        return changed == 0 ? Missing<Flag>("Flag") : Result<Flag>.Ok(flag);
    }, ct);

    public Task<Result<Stage>> Create(Stage stage, CancellationToken ct) => Write(async () =>
    {
        if (await db.Environments.AnyAsync(row => row.Key == stage.Key, ct))
            return Result<Stage>.Fail(ErrorKind.Conflict, "That environment already exists.");

        db.Environments.Add(new EnvironmentRow { Key = stage.Key });
        return Result<Stage>.Ok(stage);
    }, ct);

    public Task<Result<FlagValue>> Set(FlagValue value, CancellationToken ct) => Write(async () =>
    {
        var stage = await db.Environments.FindAsync([value.StageKey], ct);
        if (stage is null)
            return Missing<FlagValue>("Environment");
        if (!await db.Flags.AnyAsync(flag => flag.Key == value.FlagKey, ct))
            return Missing<FlagValue>("Flag");

        var previous = await db.Values.FindAsync([value.StageKey, value.FlagKey], ct);
        if ((previous?.Enabled ?? false) == value.Enabled)
            return Result<FlagValue>.Ok(value);

        if (previous is null)
            db.Values.Add(value);
        else
            db.Entry(previous).CurrentValues.SetValues(value);

        stage.Revision++;
        return Result<FlagValue>.Ok(value);
    }, ct);

    public Task<long?> Revision(string stage, CancellationToken ct) =>
        db.Environments.Where(row => row.Key == stage)
            .Select(row => (long?)row.Revision).SingleOrDefaultAsync(ct);

    public async Task<Result<Snapshot>> Read(string stage, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await Lock("Shared", ct);
        var revision = await Revision(stage, ct);
        if (revision is null)
            return Missing<Snapshot>("Environment");

        var enabled = db.Values.Where(row => row.StageKey == stage && row.Enabled).Select(row => row.FlagKey);
        var values = await db.Flags.Select(flag => new { flag.Key, Enabled = enabled.Contains(flag.Key) })
            .ToDictionaryAsync(flag => flag.Key, flag => flag.Enabled, StringComparer.Ordinal, ct);
        await transaction.CommitAsync(ct);
        return Result<Snapshot>.Ok(new Snapshot(revision.Value, values));
    }

    private async Task<Result<T>> Write<T>(Func<Task<Result<T>>> operation, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await Lock("Exclusive", ct);
        var result = await operation();
        if (result.Succeeded)
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        return result;
    }

    private Task Lock(string mode, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = 'Stagehand.Flags',
                @LockMode = {mode}, @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 51000, 'Could not acquire the flags lock.', 1;
            """, ct);

    private static Result<T> Missing<T>(string type) =>
        Result<T>.Fail(ErrorKind.Missing, $"{type} not found.");
}
