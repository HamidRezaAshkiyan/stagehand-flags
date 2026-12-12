using FlagSwitch.Core.Access;

namespace FlagSwitch.Modules.Identity.Application;

internal interface IServiceKeyStore
{
    Task<bool> IsActive(string environment, string hash, CancellationToken ct);
    Task<KeyInfo[]> List(string environment, CancellationToken ct);
    Task Add(string environment, KeyInfo info, string hash, CancellationToken ct);
    Task<KeyInfo?> Revoke(string environment, Guid id, DateTimeOffset now, CancellationToken ct);
}
