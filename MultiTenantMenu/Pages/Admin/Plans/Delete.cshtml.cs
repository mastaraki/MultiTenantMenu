using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Features;

public class DeleteModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;

    public DeleteModel(AppDbContext db, TenantMenuCache menuCache)
    {
        _db = db;
        _menuCache = menuCache;
    }

    public Feature Item { get; private set; } = null!;
    public bool IsBuiltIn => FeatureKeys.BuiltIn.Contains(Item.Key);

    private bool IsAdmin => HttpContext.Session.GetString("AdminAuth") == "1";

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        Item = feature;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        Item = feature;
        if (IsBuiltIn) return Page();

        // قبل از حذف، تننت‌های متأثر رو بگیریم
        var tenantIds = await _db.Tenants
            .Where(t => t.Plan.PlanFeatures.Any(pf => pf.FeatureId == id))
            .Select(t => t.Id)
            .ToListAsync();

        _db.Features.Remove(feature); // ردیف‌های PlanFeature هم Cascade پاک می‌شن
        await _db.SaveChangesAsync();

        foreach (var tenantId in tenantIds)
            _menuCache.Invalidate(tenantId.ToString());

        TempData["Success"] = "فیچر حذف شد.";
        return RedirectToPage("/Admin/Plans/Index");
    }
}