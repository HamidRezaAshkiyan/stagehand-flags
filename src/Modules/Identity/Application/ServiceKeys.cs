using FlagSwitch.Core;
using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;
using FlagSwitch.Modules.Identity.Domain;

namespace FlagSwitch.Modules.Identity.Application;

internal interface IServiceKeyStore
{
    Task<bool> IsActive(string environment, string hash, CancellationToken ct);
    Task<KeyInfo[]> List(string environment, CancellationToken ct);
    Task Add(string environment, KeyInfo info, string hash, CancellationToken ct);
    Task<KeyInfo?> Revoke(string environment, Guid id, DateTimeOffset now, CancellationToken ct);
}

internal sealed class ServiceKeys(IServiceKeyStore store, IEnvironmentCatalog environments, TimeProvider clock)
    : IServiceKeys, IServiceAccess
{
    public Task<bool> CanRead(string environment, string credential, CancellationToken ct) =>
        ServiceCredential.IsWellFormed(credential)
            ? store.IsActive(environment, ServiceCredential.Hash(credential), ct)
            : Task.FromResult(false);

    public async Task<Result<KeyInfo[]>> List(string environment, CancellationToken ct) =>
        await environments.Exists(environment, ct)
            ? Result<KeyInfo[]>.Ok(await store.List(environment, ct))
            : Result<KeyInfo[]>.Fail(ErrorKind.Missing, "Environment not found.");

    public async Task<Result<IssuedKey>> Issue(string environment, string? name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            return Result<IssuedKey>.Fail(ErrorKind.Invalid, "Provide a name of up to 100 characters.");
        if (!await environments.Exists(environment, ct))
            return Result<IssuedKey>.Fail(ErrorKind.Missing, "Environment not found.");

        var secret = ServiceCredential.Generate();
        var key = new KeyInfo(Guid.NewGuid(), name.Trim(), clock.GetUtcNow(), null);
        await store.Add(environment, key, ServiceCredential.Hash(secret), ct);
        return Result<IssuedKey>.Ok(new IssuedKey(key, secret));
    }

    public async Task<Result<KeyInfo>> Revoke(string environment, Guid id, CancellationToken ct)
    {
        var key = await store.Revoke(environment, id, clock.GetUtcNow(), ct);
        return key is null ? Result<KeyInfo>.Fail(ErrorKind.Missing, "Service key not found.")
            : Result<KeyInfo>.Ok(key);
    }
}
