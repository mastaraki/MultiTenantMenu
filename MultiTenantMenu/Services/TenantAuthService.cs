using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Services;

public class TenantAuthService: ITenantAuthService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly TenantContext _tenant;

    public TenantAuthService(AppDbContext db, IHttpContextAccessor accessor, TenantContext tenant)
    {
        _db = db;
        _accessor = accessor;
        _tenant = tenant;
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        var tanant = _tenant.CurrentTenant;

        if (tanant == null)
            return false;

        var user = await _db.TenantUsers
            .FirstOrDefaultAsync(u => u.Username == username && u.TenantId == tanant.Id);

        if (user == null)
            return false;

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return false;

        _accessor.HttpContext.Session.SetInt32("TenantUserId", user.Id);

        return true;
    }

    public void Logout()
    {
        _accessor.HttpContext.Session.Remove("TenantUserId");
    }

    public async Task<TenantUser> GetCurrentUserAsync()
    {
        var id = _accessor.HttpContext.Session.GetInt32("TenantUserId");

        if (id == null)
            return null;

        return await _db.TenantUsers.FirstOrDefaultAsync(u => u.Id == id);
    }
}
