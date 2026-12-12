using Stagehand.UseCases.Flags;
using Stagehand.Web.Dashboard;
using Stagehand.Core;
using Stagehand.Core.Access;
using Stagehand.Core.Flags;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Stagehand.Web.Pages;

public sealed class IndexModel(IManageFlags flags, IServiceKeys keys, LoadDashboard dashboard) : PageModel
{
    public FlagGrid Grid { get; private set; } = new([], [], []);
    public Dictionary<(string Stage, string Flag), bool> Values { get; private set; } = [];
    public KeyInfo[] Keys { get; private set; } = [];
    public string? EnvironmentKey { get; private set; }
    public string? IssuedSecret { get; private set; }

    public Task OnGetAsync(string? stage, CancellationToken ct) => Load(stage, ct);

    public async Task<IActionResult> OnPostCreateFlagAsync(string? key, string? description, CancellationToken ct) =>
        await Finish(await flags.Create(key, description, ct), null, ct);

    public async Task<IActionResult> OnPostEditAsync(string key, string? description, CancellationToken ct) =>
        await Finish(await flags.Edit(key, description, ct), null, ct);

    public async Task<IActionResult> OnPostCreateStageAsync(string? key, CancellationToken ct) =>
        await Finish(await flags.CreateStage(key, ct), null, ct);

    public async Task<IActionResult> OnPostSetAsync(string stage, string key, bool? enabled, CancellationToken ct) =>
        await Finish(enabled is bool value ? await flags.Set(stage, key, value, ct)
            : Result<FlagValue>.Fail(ErrorKind.Invalid, "Provide an enabled value."), null, ct);

    public async Task<IActionResult> OnPostIssueAsync(string stage, string? name, CancellationToken ct)
    {
        var result = await keys.Issue(stage, name, ct);
        if (result.Succeeded)
        {
            Response.Headers.CacheControl = "no-store";
            IssuedSecret = result.Value.Secret;
            await Load(stage, ct);
            return Page();
        }

        return await Finish(result, stage, ct);
    }

    public async Task<IActionResult> OnPostRevokeAsync(string stage, Guid id, CancellationToken ct) =>
        await Finish(await keys.Revoke(stage, id, ct), stage, ct);

    private async Task<IActionResult> Finish<T>(Result<T> result, string? stage, CancellationToken ct)
    {
        if (result.Succeeded)
            return RedirectToPage(new { stage });

        ModelState.AddModelError("", result.Error!.Message);
        await Load(stage, ct);
        return Page();
    }

    private async Task Load(string? stage, CancellationToken ct)
    {
        var view = await dashboard.Load(stage, ct);
        (Grid, Values, EnvironmentKey, Keys) = (view.Grid, view.Values, view.Environment, view.Keys);
    }
}
