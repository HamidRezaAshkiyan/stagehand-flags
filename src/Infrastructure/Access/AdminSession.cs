using Microsoft.AspNetCore.Identity;
using Stagehand.Core.Access;

namespace Stagehand.Infrastructure.Access;

internal sealed class AdminSession(SignInManager<IdentityUser> signIn) : IAdminSession
{
    public async Task<bool> SignIn(string username, string password)
    {
        signIn.AuthenticationScheme = IdentityConstants.BearerScheme;
        var result = await signIn.PasswordSignInAsync(username, password,
            isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded;
    }
}
