using Stagehand.Core.Access;
using Stagehand.Modules.Dashboard.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Stagehand.Modules.Dashboard;

public static class DashboardModule
{
    public static void AddDashboard(this IServiceCollection services)
    {
        services.AddScoped<LoadDashboard>();
        services.AddRazorPages(options => options.Conventions.AuthorizePage("/Index", AccessPolicies.Dashboard));
    }
}
