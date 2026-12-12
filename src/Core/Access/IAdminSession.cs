namespace Stagehand.Core.Access;

public interface IAdminSession
{
    Task<bool> SignIn(string username, string password);
}
