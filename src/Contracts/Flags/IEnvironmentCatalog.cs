namespace FlagSwitch.Core.Flags;

public interface IEnvironmentCatalog
{
    Task<bool> Exists(string environment, CancellationToken ct);
}
