using FlagSwitch.Core.Delivery;
using FlagSwitch.Core.Flags;
using FlagSwitch.Sql;
using FlagSwitch.Web;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("SqlServer")
    ?? throw new InvalidOperationException("Set ConnectionStrings__SqlServer.");
builder.Services.AddDbContext<Database>(options => options.UseSqlServer(connection));
builder.Services.AddScoped<IFlagStore, FlagStore>();
builder.Services.AddScoped<ManageFlags>();
builder.Services.AddScoped<DeliverFlags>();
builder.Services.AddProblemDetails();
builder.Services.AddRazorPages(options => options.Conventions.AuthorizePage("/Index", AccessPolicies.Dashboard));
builder.Services.AddBuiltInAccess(builder.Configuration);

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
