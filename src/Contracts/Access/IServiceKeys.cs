namespace FlagSwitch.Core.Access;

public interface IServiceKeys
{
    Task<Result<KeyInfo[]>> List(string environment, CancellationToken ct);
    Task<Result<IssuedKey>> Issue(string environment, string? name, CancellationToken ct);
    Task<Result<KeyInfo>> Revoke(string environment, Guid id, CancellationToken ct);
}
