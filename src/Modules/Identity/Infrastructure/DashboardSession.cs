using FlagSwitch.Core.Access;
using Microsoft.AspNetCore.Identity;

namespace FlagSwitch.Modules.Identity.Infrastructure;

internal sealed class DashboardSession(SignInManager<IdentityUser> signIn) : IDashboardSession
{
    public async Task<bool> SignIn(string username, string password) =>
        (await signIn.PasswordSignInAsync(username, password, false, lockoutOnFailure: true)).Succeeded;

    public Task SignOut() => signIn.SignOutAsync();
}
