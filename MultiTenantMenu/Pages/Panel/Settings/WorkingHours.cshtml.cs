using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.Settings;

public class WorkingHoursModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;

    public string WorkingHours { get; set; }

    public WorkingHoursModel(AppDbContext db, TenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public void OnGet()
    {
        var tanant = _tenant.CurrentTenant;
        WorkingHours = tanant.WorkingTimesJson;
    }

    public async Task<IActionResult> OnPost(string workingHours)
    {
        var tanant = await _db.Tenants.FindAsync(_tenant.CurrentTenant.Id);
        tanant.WorkingTimesJson = workingHours;

        await _db.SaveChangesAsync();
        return RedirectToPage("WorkingHours");
    }
}
