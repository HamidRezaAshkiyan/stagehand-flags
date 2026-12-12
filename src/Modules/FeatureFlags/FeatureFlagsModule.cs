using Stagehand.Core.Delivery;
using Stagehand.Core.Flags;
using Stagehand.Modules.FeatureFlags.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Stagehand.Modules.FeatureFlags;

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
