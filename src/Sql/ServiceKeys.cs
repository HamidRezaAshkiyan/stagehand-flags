using System.Security.Cryptography;
using System.Text;
using FlagSwitch.Core;
using FlagSwitch.Core.Access;
using Microsoft.EntityFrameworkCore;

namespace FlagSwitch.Sql;

public sealed class ServiceKeys(Database db, TimeProvider clock) : IServiceKeys, IServiceAccess
{
    public Task<bool> CanRead(string environment, string credential, CancellationToken ct)
    {
        if (credential.Length != 64 || !credential.All(Uri.IsHexDigit))
            return Task.FromResult(false);

        var hash = Hash(credential);
        return db.ServiceKeys.AnyAsync(key => key.Environment == environment &&
            key.Hash == hash && key.RevokedUtc == null, ct);
    }

    public async Task<Result<KeyInfo[]>> List(string environment, CancellationToken ct)
    {
        if (!await db.Environments.AnyAsync(row => row.Key == environment, ct))
            return Result<KeyInfo[]>.Fail(ErrorKind.Missing, "Environment not found.");

        var keys = await db.ServiceKeys.Where(row => row.Environment == environment)
            .OrderByDescending(row => row.CreatedUtc)
            .Select(row => new KeyInfo(row.Id, row.Name, row.CreatedUtc, row.RevokedUtc)).ToArrayAsync(ct);
        return Result<KeyInfo[]>.Ok(keys);
    }

    public async Task<Result<IssuedKey>> Issue(string environment, string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            return Result<IssuedKey>.Fail(ErrorKind.Invalid, "Provide a name of up to 100 characters.");
        if (!await db.Environments.AnyAsync(row => row.Key == environment, ct))
            return Result<IssuedKey>.Fail(ErrorKind.Missing, "Environment not found.");

        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var row = new ServiceKeyRow
        {
            Id = Guid.NewGuid(), Environment = environment, Name = name.Trim(),
            Hash = Hash(secret), CreatedUtc = clock.GetUtcNow()
        };
        db.ServiceKeys.Add(row);
        await db.SaveChangesAsync(ct);
        return Result<IssuedKey>.Ok(new IssuedKey(Info(row), secret));
    }

    public async Task<Result<KeyInfo>> Revoke(string environment, Guid id, CancellationToken ct)
    {
        var keys = db.ServiceKeys.Where(row => row.Environment == environment && row.Id == id);
        var now = clock.GetUtcNow();
        await keys.Where(row => row.RevokedUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.RevokedUtc, now), ct);
        var key = await keys.AsNoTracking().SingleOrDefaultAsync(ct);
        return key is null ? Result<KeyInfo>.Fail(ErrorKind.Missing, "Service key not found.")
            : Result<KeyInfo>.Ok(Info(key));
    }

    private static KeyInfo Info(ServiceKeyRow row) => new(row.Id, row.Name, row.CreatedUtc, row.RevokedUtc);

    private static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
