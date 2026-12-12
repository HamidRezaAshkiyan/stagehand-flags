using Microsoft.AspNetCore.Authorization;
using Stagehand.Core.Access;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Stagehand.Modules.Dashboard.Pages;

[AllowAnonymous]
public sealed class LoginModel(IDashboardSession signIn) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            var signedIn = await signIn.SignIn(Username, Password);
            if (signedIn)
                return RedirectToPage("/Index");
        }

        ModelState.AddModelError("", "Sign-in failed. Check your credentials or try again later.");
        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await signIn.SignOut();
        return RedirectToPage("/Login");
    }
}
