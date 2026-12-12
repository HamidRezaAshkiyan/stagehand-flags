namespace Stagehand.Core.Access;

public interface IDashboardSession
{
    Task<bool> SignIn(string username, string password);
    Task SignOut();
}
