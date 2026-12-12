namespace FlagSwitch.Core.Access;

public interface IServiceAccess
{
    Task<bool> CanRead(string environment, string credential, CancellationToken ct);
}
