using System.Collections.Frozen;

namespace FlagSwitch.Client;

internal sealed class SnapshotCache
{
    private FrozenDictionary<string, bool> flags = FrozenDictionary<string, bool>.Empty;

    public FrozenDictionary<string, bool> Flags => Volatile.Read(ref flags);

    public void Replace(Dictionary<string, bool> snapshot) =>
        Volatile.Write(ref flags, snapshot.ToFrozenDictionary(StringComparer.Ordinal));
}
