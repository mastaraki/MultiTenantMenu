using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Services
{
    public interface ITenantAuthService
    {
        Task<bool> LoginAsync(string username, string password);

        void Logout();

        Task<TenantUser> GetCurrentUserAsync();
    }
}
