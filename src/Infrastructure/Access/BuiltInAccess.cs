using Stagehand.UseCases.Access;
using Stagehand.Infrastructure.Data;
using Stagehand.Core.Access;
using Stagehand.Infrastructure.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;

namespace Stagehand.Infrastructure.Access;

public static class BuiltInAccess
{
    private const string AdminRole = "FlagAdmin";
    public static void AddBuiltInAccess(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IDashboardSession, DashboardSession>();
        services.AddScoped<IAdminSession, AdminSession>();
        services.AddScoped<IServiceKeyStore, SqlServiceKeyStore>();
        services.AddScoped<ServiceKeys>();
        services.AddScoped<IServiceAccess>(sp => sp.GetRequiredService<ServiceKeys>());
        services.AddScoped<IServiceKeys>(sp => sp.GetRequiredService<ServiceKeys>());

        services.AddIdentityApiEndpoints<IdentityUser>(options =>
        {
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Password.RequiredLength = 12;
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<Database>();

        var keyPath = config["Access:DataProtectionPath"];
        if (!string.IsNullOrWhiteSpace(keyPath))
        {
            services.AddDataProtection().SetApplicationName("Stagehand")
                .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        }

        services.ConfigureApplicationCookie(options => options.LoginPath = "/Login");
        services.AddAuthorizationBuilder()
            .AddPolicy(AccessPolicies.Dashboard, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser().RequireRole(AdminRole))
            .AddPolicy(AccessPolicies.AdminApi, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
                .RequireAuthenticatedUser().RequireRole(AdminRole));
    }

    public static async Task InitializeBuiltInAccess(this WebApplication app)
    {
        var password = app.Configuration["Access:BootstrapPassword"];
        if (string.IsNullOrEmpty(password))
            return;

        var username = app.Configuration["Access:BootstrapUsername"] ?? "admin";
        await using var scope = app.Services.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        if (!await roles.RoleExistsAsync(AdminRole))
            EnsureSuccess(await roles.CreateAsync(new IdentityRole(AdminRole)));

        var user = await users.FindByNameAsync(username);
        if (user is null)
        {
            user = new IdentityUser(username);
            EnsureSuccess(await users.CreateAsync(user, password));
        }

        if (!await users.IsInRoleAsync(user, AdminRole))
            EnsureSuccess(await users.AddToRoleAsync(user, AdminRole));
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
