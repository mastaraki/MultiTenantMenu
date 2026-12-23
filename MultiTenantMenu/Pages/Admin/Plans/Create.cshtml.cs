using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Features;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;

    public CreateModel(AppDbContext db, TenantMenuCache menuCache)
    {
        _db = db;
        _menuCache = menuCache;
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    public List<Plan> Plans { get; private set; } = new();

    public class InputModel
    {
        [Required(ErrorMessage = "????? ?????? ???"), MaxLength(100)]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "???? ?????? ???")]
        [RegularExpression("^[a-z0-9_]{2,50}$",
            ErrorMessage = "??? ???? ???? ???????? ??? ? _")]
        public string Key { get; set; } = "";

        public List<int> PlanIds { get; set; } = new();
    }

    private bool IsAdmin => HttpContext.Session.GetString("AdminAuth") == "1";

    private async Task LoadPlansAsync() =>
        Plans = await _db.Plans.AsNoTracking().OrderBy(p => p.Id).ToListAsync();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");
        await LoadPlansAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        if (ModelState.IsValid && await _db.Features.AnyAsync(f => f.Key == Input.Key))
            ModelState.AddModelError("Input.Key", "??? ???? ????? ??? ???.");

        if (!ModelState.IsValid)
        {
            await LoadPlansAsync();
            return Page();
        }

        var planIds = await _db.Plans
            .Where(p => Input.PlanIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();

        var feature = new Feature { Key = Input.Key, Title = Input.Title.Trim() };
        foreach (var planId in planIds)
            feature.PlanFeatures.Add(new PlanFeature { PlanId = planId });

        _db.Features.Add(feature);
        await _db.SaveChangesAsync();

        var tenantIds = await _db.Tenants
            .Where(t => planIds.Contains(t.PlanId))
            .Select(t => t.Id)
            .ToListAsync();

        foreach (var tenantId in tenantIds)
            _menuCache.Invalidate(tenantId.ToString());

        TempData["Success"] = "???? ????? ??.";
        return RedirectToPage("/Admin/Plans/Index");
    }
}