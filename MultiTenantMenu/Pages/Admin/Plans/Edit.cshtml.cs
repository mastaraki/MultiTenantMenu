using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Features;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;

    public EditModel(AppDbContext db, TenantMenuCache menuCache)
    {
        _db = db;
        _menuCache = menuCache;
    }

    [BindProperty, Required(ErrorMessage = "عنوان الزامی است"), MaxLength(100)]
    public string Title { get; set; } = "";

    public string Key { get; private set; } = "";

    private bool IsAdmin => HttpContext.Session.GetString("AdminAuth") == "1";

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        Title = feature.Title;
        Key = feature.Key;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        Key = feature.Key;
        if (!ModelState.IsValid) return Page();

        feature.Title = Title.Trim();
        await _db.SaveChangesAsync();

        var tenantIds = await _db.Tenants
            .Where(t => t.Plan.PlanFeatures.Any(pf => pf.FeatureId == id))
            .Select(t => t.Id)
            .ToListAsync();

        foreach (var tenantId in tenantIds)
            _menuCache.Invalidate(tenantId.ToString());

        TempData["Success"] = "فیچر ویرایش شد.";
        return RedirectToPage("/Admin/Plans/Index");
    }
}