using Stagehand.Core.Access;
using Stagehand.Core.Flags;

namespace Stagehand.Modules.Dashboard.Domain;

public sealed record DashboardView(FlagGrid Grid, Dictionary<(string Stage, string Flag), bool> Values,
    string? Environment, KeyInfo[] Keys);
