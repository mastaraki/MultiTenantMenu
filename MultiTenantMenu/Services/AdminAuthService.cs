using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using System.Security.Cryptography;

namespace MultiTenantMenu.Services
{

    public class AdminAuthService : IAdminAuthService
    {
        private readonly AppDbContext _context;

        public AdminAuthService(AppDbContext context)
        {
            _context = context;
        }

        public bool Login(string username, string password)
        {
            var hash = HashPassword(password.Trim());
            var user = _context.AdminUsers.FirstOrDefault(x => x.Username == username && x.PasswordHash == hash);
            return user != null;
        }

        public bool IsLoggedIn(HttpContext context)
        {
            return context.Session.GetString("AdminAuth") == "1";
        }

        public void Logout(HttpContext context)
        {
            context.Session.Remove("AdminAuth");
        }

        private string HashPassword(string input)
        {
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input)));
        }
    }
}