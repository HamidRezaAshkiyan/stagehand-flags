using Stagehand.Core.Access;
using Microsoft.AspNetCore.Identity;

namespace Stagehand.Infrastructure.Access;

internal sealed class DashboardSession(SignInManager<IdentityUser> signIn) : IDashboardSession
{
    public async Task<bool> SignIn(string username, string password) =>
        (await signIn.PasswordSignInAsync(username, password, false, lockoutOnFailure: true)).Succeeded;

    public Task SignOut() => signIn.SignOutAsync();
}
