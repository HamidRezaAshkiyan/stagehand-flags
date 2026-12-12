using Stagehand.Modules.Dashboard;
using Stagehand.Modules.FeatureFlags;
using Stagehand.Modules.Identity;
using Stagehand.Web.Migrations;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("SqlServer")
    ?? throw new InvalidOperationException("Set ConnectionStrings__SqlServer.");
builder.Services.AddDbContext<Database>(options => options.UseSqlServer(connection));
builder.Services.AddFeatureFlags(connection);
builder.Services.AddBuiltInAccess(builder.Configuration, connection);
builder.Services.AddDashboard();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.MapStaticAssets();
app.UseAuthentication();
app.UseAuthorization();

app.MapBuiltInAccess();
app.MapFlagApi();
app.MapRazorPages();
app.MapGet("/health/live", () => TypedResults.NoContent()).AllowAnonymous();

if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<Database>().Database.MigrateAsync();
}

await app.InitializeBuiltInAccess();
await app.RunAsync();
