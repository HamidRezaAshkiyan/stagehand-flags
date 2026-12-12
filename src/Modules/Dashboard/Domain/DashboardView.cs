using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;

namespace FlagSwitch.Modules.Dashboard.Domain;

public sealed record DashboardView(FlagGrid Grid, Dictionary<(string Stage, string Flag), bool> Values,
    string? Environment, KeyInfo[] Keys);
