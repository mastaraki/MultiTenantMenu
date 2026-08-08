using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Tenant;
using Microsoft.EntityFrameworkCore;

namespace MultiTenantMenu.Pages.Panel;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;

    public Data.Entities.Tenant Tenant { get; set; }
    public int TodayViews { get; set; }
    public int Last7Days { get; set; }
    public int Last30Days { get; set; }

    public IndexModel(AppDbContext db, TenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public async Task OnGet()
    {
        Tenant = _tenant.CurrentTenant;

        TodayViews = await _db.MenuViewLogs
            .CountAsync(v => v.TenantId == Tenant.Id &&
                             v.ViewedAt.Date == DateTime.UtcNow.Date);

        Last7Days = await _db.MenuViewLogs
            .CountAsync(v => v.TenantId == Tenant.Id &&
                             v.ViewedAt >= DateTime.UtcNow.AddDays(-7));

        Last30Days = await _db.MenuViewLogs
            .CountAsync(v => v.TenantId == Tenant.Id &&
                             v.ViewedAt >= DateTime.UtcNow.AddDays(-30));
    }
}
