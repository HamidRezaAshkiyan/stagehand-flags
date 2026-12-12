namespace FlagSwitch.Core.Access;

public sealed record KeyInfo(Guid Id, string Name, DateTimeOffset CreatedUtc, DateTimeOffset? RevokedUtc);
public sealed record IssuedKey(KeyInfo Key, string Secret);

public interface IServiceAccess
{
    Task<bool> CanRead(string environment, string credential, CancellationToken ct);
}

public interface IServiceKeys
{
    Task<Result<KeyInfo[]>> List(string environment, CancellationToken ct);
    Task<Result<IssuedKey>> Issue(string environment, string? name, CancellationToken ct);
    Task<Result<KeyInfo>> Revoke(string environment, Guid id, CancellationToken ct);
}

public interface IDashboardSession
{
    Task<bool> SignIn(string username, string password);
    Task SignOut();
}
