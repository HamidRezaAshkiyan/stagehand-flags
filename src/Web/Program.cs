using Stagehand.UseCases.Flags;
using Microsoft.EntityFrameworkCore;
using Stagehand.Core.Access;
using Stagehand.Core.Flags;
using Stagehand.Infrastructure.Access;
using Stagehand.Infrastructure.Flags;
using Stagehand.Web.Dashboard;
using Stagehand.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("SqlServer")
    ?? throw new InvalidOperationException("Set ConnectionStrings__SqlServer.");
builder.Services.AddDbContext<Database>(options => options.UseSqlServer(connection));
builder.Services.AddScoped<FlagStore>();
builder.Services.AddScoped<IFlagStore>(sp => sp.GetRequiredService<FlagStore>());
builder.Services.AddScoped<IEnvironmentCatalog>(sp => sp.GetRequiredService<FlagStore>());
builder.Services.AddScoped<IManageFlags, ManageFlags>();
builder.Services.AddScoped<DeliverFlags>();
builder.Services.AddBuiltInAccess(builder.Configuration);
builder.Services.AddScoped<LoadDashboard>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddRazorPages(options => options.Conventions.AuthorizePage("/Index", AccessPolicies.Dashboard));

var app = builder.Build();
app.UseExceptionHandler();
app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<Database>().Database.MigrateAsync();
}

await app.InitializeBuiltInAccess();
await app.RunAsync();
