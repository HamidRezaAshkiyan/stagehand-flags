using Microsoft.FeatureManagement;

namespace FlagSwitch.Client;

internal sealed class RemoteDefinitions(SnapshotCache cache, ConfigurationFeatureDefinitionProvider local)
    : IFeatureDefinitionProvider
{
    public async Task<FeatureDefinition> GetFeatureDefinitionAsync(string featureName) =>
        cache.Flags.TryGetValue(featureName, out var enabled)
            ? Definition(featureName, enabled)
            : await local.GetFeatureDefinitionAsync(featureName);

    public async IAsyncEnumerable<FeatureDefinition> GetAllFeatureDefinitionsAsync()
    {
        var flags = cache.Flags;
        foreach (var (key, enabled) in flags)
            yield return Definition(key, enabled);

        await foreach (var definition in local.GetAllFeatureDefinitionsAsync())
        {
            if (!flags.ContainsKey(definition.Name))
                yield return definition;
        }
    }

    private static FeatureDefinition Definition(string name, bool enabled) => new()
    {
        Name = name,
        EnabledFor = enabled ? [new FeatureFilterConfiguration { Name = "AlwaysOn" }] : []
    };
}
