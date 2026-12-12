using FlagSwitch.Core.Delivery;
using FlagSwitch.Core.Flags;
using FlagSwitch.Modules.FeatureFlags.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FlagSwitch.Modules.FeatureFlags;

public static class FeatureFlagsModule
{
    public static void AddFeatureFlags(this IServiceCollection services, string connection)
    {
        services.AddDbContext<FlagsDb>(options => options.UseSqlServer(connection));
        services.AddScoped<FlagStore>();
        services.AddScoped<IFlagStore>(sp => sp.GetRequiredService<FlagStore>());
        services.AddScoped<IEnvironmentCatalog>(sp => sp.GetRequiredService<FlagStore>());
        services.AddScoped<IManageFlags, ManageFlags>();
        services.AddScoped<DeliverFlags>();
    }
}
