namespace MultiTenantMenu.Services
{
    public interface IAdminAuthService
    {
        bool Login(string username, string password);
        bool IsLoggedIn(HttpContext context);
        void Logout(HttpContext context);
    }
}
