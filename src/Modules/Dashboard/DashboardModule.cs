using FlagSwitch.Core.Access;
using FlagSwitch.Modules.Dashboard.Application;
using Microsoft.Extensions.DependencyInjection;

namespace FlagSwitch.Modules.Dashboard;

public static class DashboardModule
{
    public static void AddDashboard(this IServiceCollection services)
    {
        services.AddScoped<LoadDashboard>();
        services.AddRazorPages(options => options.Conventions.AuthorizePage("/Index", AccessPolicies.Dashboard));
    }
}
