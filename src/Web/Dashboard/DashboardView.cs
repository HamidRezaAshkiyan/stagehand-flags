using Stagehand.Core.Access;
using Stagehand.Core.Flags;

namespace Stagehand.Web.Dashboard;

public sealed record DashboardView(FlagGrid Grid, Dictionary<(string Stage, string Flag), bool> Values,
    string? Environment, KeyInfo[] Keys);
