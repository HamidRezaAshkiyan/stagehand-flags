using Stagehand.Infrastructure.Data;
using Stagehand.Core.Access;
using Stagehand.UseCases.Access;
using Microsoft.EntityFrameworkCore;

namespace Stagehand.Infrastructure.Access;

internal sealed class SqlServiceKeyStore(Database db) : IServiceKeyStore
{
    public Task<bool> IsActive(string environment, string hash, CancellationToken ct) =>
        db.ServiceKeys.AnyAsync(key => key.Environment == environment &&
            key.Hash == hash && key.RevokedUtc == null, ct);

    public Task<KeyInfo[]> List(string environment, CancellationToken ct) =>
        db.ServiceKeys.Where(row => row.Environment == environment)
            .OrderByDescending(row => row.CreatedUtc)
            .Select(row => new KeyInfo(row.Id, row.Name, row.CreatedUtc, row.RevokedUtc)).ToArrayAsync(ct);

    public async Task Add(string environment, KeyInfo info, string hash, CancellationToken ct)
    {
        db.ServiceKeys.Add(new ServiceKeyRow
        {
            Id = info.Id, Environment = environment, Name = info.Name,
            Hash = hash, CreatedUtc = info.CreatedUtc
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<KeyInfo?> Revoke(string environment, Guid id, DateTimeOffset now, CancellationToken ct)
    {
        var keys = db.ServiceKeys.Where(row => row.Environment == environment && row.Id == id);
        await keys.Where(row => row.RevokedUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.RevokedUtc, now), ct);
        var key = await keys.AsNoTracking().SingleOrDefaultAsync(ct);
        return key is null ? null : Info(key);
    }

    private static KeyInfo Info(ServiceKeyRow row) => new(row.Id, row.Name, row.CreatedUtc, row.RevokedUtc);
}
