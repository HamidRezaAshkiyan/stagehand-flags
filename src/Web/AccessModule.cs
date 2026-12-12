using FlagSwitch.Core.Access;
using FlagSwitch.Sql;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;

namespace FlagSwitch.Web;

public static class AccessPolicies
{
    public const string Dashboard = "Flags.Dashboard";
    public const string AdminApi = "Flags.AdminApi";
    public const string AdminRole = "FlagAdmin";
}

public static class BuiltInAccess
{
    public static void AddBuiltInAccess(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton(TimeProvider.System);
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
            services.AddDataProtection().SetApplicationName("FlagSwitch")
                .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        }

        services.ConfigureApplicationCookie(options => options.LoginPath = "/Login");
        services.AddAuthorizationBuilder()
            .AddPolicy(AccessPolicies.Dashboard, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme)
                .RequireAuthenticatedUser().RequireRole(AccessPolicies.AdminRole))
            .AddPolicy(AccessPolicies.AdminApi, policy => policy
                .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
                .RequireAuthenticatedUser().RequireRole(AccessPolicies.AdminRole));
    }

    public static void MapBuiltInAccess(this WebApplication app)
    {
        app.MapPost("/api/admin/login", async (LoginRequest request,
            SignInManager<IdentityUser> signIn) =>
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                return Results.Unauthorized();

            signIn.AuthenticationScheme = IdentityConstants.BearerScheme;
            var result = await signIn.PasswordSignInAsync(request.Username, request.Password,
                isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded ? Results.Empty : Results.Unauthorized();
        }).AllowAnonymous();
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
        if (!await roles.RoleExistsAsync(AccessPolicies.AdminRole))
            EnsureSuccess(await roles.CreateAsync(new IdentityRole(AccessPolicies.AdminRole)));

        var user = await users.FindByNameAsync(username);
        if (user is null)
        {
            user = new IdentityUser(username);
            EnsureSuccess(await users.CreateAsync(user, password));
        }

        if (!await users.IsInRoleAsync(user, AccessPolicies.AdminRole))
            EnsureSuccess(await users.AddToRoleAsync(user, AccessPolicies.AdminRole));
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }

    private sealed record LoginRequest(string Username, string Password);
}
