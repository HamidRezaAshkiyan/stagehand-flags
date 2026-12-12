using FlagSwitch.Core;
using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FlagSwitch.Web.Pages;

public sealed class IndexModel(ManageFlags flags, IServiceKeys keys) : PageModel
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
        Grid = await flags.Grid(ct);
        Values = Grid.Values.ToDictionary(value => (value.StageKey, value.FlagKey), value => value.Enabled);
        EnvironmentKey = Grid.Stages.FirstOrDefault(candidate => candidate.Key == stage)?.Key;
        if (EnvironmentKey is not null)
        {
            var listed = await keys.List(EnvironmentKey, ct);
            if (listed.Succeeded)
                Keys = listed.Value;
        }
    }
}
