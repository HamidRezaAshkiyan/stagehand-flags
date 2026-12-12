using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;
using FlagSwitch.Modules.Dashboard.Domain;

namespace FlagSwitch.Modules.Dashboard.Application;

public sealed class LoadDashboard(IManageFlags flags, IServiceKeys keys)
{
    public async Task<DashboardView> Load(string? stage, CancellationToken ct)
    {
        var grid = await flags.Grid(ct);
        var values = grid.Values.ToDictionary(value => (value.StageKey, value.FlagKey), value => value.Enabled);
        var environment = grid.Stages.FirstOrDefault(candidate => candidate.Key == stage)?.Key;
        var listed = environment is null ? null : await keys.List(environment, ct);
        return new DashboardView(grid, values, environment, listed is { Succeeded: true } ? listed.Value : []);
    }
}
