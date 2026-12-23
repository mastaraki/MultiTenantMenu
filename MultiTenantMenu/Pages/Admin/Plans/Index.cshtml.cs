using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Plans;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;

    public IndexModel(AppDbContext db, TenantMenuCache menuCache)
    {
        _db = db;
        _menuCache = menuCache;
    }

    public List<Plan> Plans { get; private set; } = new();
    public List<Feature> Features { get; private set; } = new();

    [BindProperty]
    public List<string> Selected { get; set; } = new(); // "planId:featureId"

    private bool IsAdmin => HttpContext.Session.GetString("AdminAuth") == "1";

    public async Task<IActionResult> OnGetAsync()
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        Plans = await _db.Plans
            .AsNoTracking()
            .Include(p => p.PlanFeatures)
            .OrderBy(p => p.Id)
            .ToListAsync();

        Features = await _db.Features
            .AsNoTracking()
            .OrderBy(f => f.Id)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var planIds = await _db.Plans.Select(p => p.Id).ToListAsync();
        var features = await _db.Features.AsNoTracking().ToListAsync();

        // ۱) خواندن تیک‌های معتبر
        var wanted = new HashSet<(int PlanId, int FeatureId)>();
        foreach (var value in Selected)
        {
            var parts = value.Split(':');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var planId) &&
                int.TryParse(parts[1], out var featureId) &&
                planIds.Contains(planId) &&
                features.Any(f => f.Id == featureId))
            {
                wanted.Add((planId, featureId));
            }
        }

        // ۲) اعمال وابستگی‌ها
        var ordering = features.FirstOrDefault(f => f.Key == FeatureKeys.Ordering);
        if (ordering != null)
        {
            string[] needOrdering =
            {
                FeatureKeys.PerTableQr,
                FeatureKeys.Takeaway,
                FeatureKeys.Delivery,
                FeatureKeys.OnlinePayment
            };

            var dependentIds = features
                .Where(f => needOrdering.Contains(f.Key))
                .Select(f => f.Id)
                .ToHashSet();

            foreach (var item in wanted.Where(w => dependentIds.Contains(w.FeatureId)).ToList())
                wanted.Add((item.PlanId, ordering.Id));
        }

        // ۳) مقایسه با وضعیت فعلی
        var current = await _db.PlanFeatures.ToListAsync();
        var existing = current.Select(c => (c.PlanId, c.FeatureId)).ToHashSet();

        var toRemove = current
            .Where(c => !wanted.Contains((c.PlanId, c.FeatureId)))
            .ToList();

        var toAdd = wanted
            .Where(w => !existing.Contains(w))
            .Select(w => new PlanFeature { PlanId = w.PlanId, FeatureId = w.FeatureId })
            .ToList();

        var changedPlanIds = toRemove.Select(x => x.PlanId)
            .Concat(toAdd.Select(x => x.PlanId))
            .Distinct()
            .ToList();

        // ۴) ذخیره
        _db.PlanFeatures.RemoveRange(toRemove);
        _db.PlanFeatures.AddRange(toAdd);
        await _db.SaveChangesAsync();

        // ۵) پاک کردن کش (بعد از ثبت موفق)
        await InvalidatePlansAsync(changedPlanIds);

        TempData["Success"] = "فیچرهای پلن‌ها ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddAsync(string? title, string? key)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        title = title?.Trim() ?? "";
        key = key?.Trim().ToLowerInvariant() ?? "";

        if (title.Length is 0 or > 100 ||
            !System.Text.RegularExpressions.Regex.IsMatch(key, "^[a-z0-9_]{2,50}$"))
            TempData["Error"] = "عنوان یا کلید معتبر نیست.";
        else if (await _db.Features.AnyAsync(f => f.Key == key))
            TempData["Error"] = "این کلید قبلاً ثبت شده.";
        else
        {
            _db.Features.Add(new Feature { Title = title, Key = key });
            await _db.SaveChangesAsync();
            // هنوز به پلنی وصل نیست، پس کشی تغییر نمی‌کند
            TempData["Success"] = "فیچر اضافه شد. پلن‌هایش را تیک بزنید و ذخیره کنید.";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(int id, string? title)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        title = title?.Trim() ?? "";
        if (title.Length is 0 or > 100)
            TempData["Error"] = "عنوان معتبر نیست.";
        else
        {
            feature.Title = title;
            await _db.SaveChangesAsync();
            await InvalidatePlansAsync(await PlanIdsOfAsync(id));
            TempData["Success"] = "عنوان ویرایش شد.";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");

        var feature = await _db.Features.FindAsync(id);
        if (feature == null) return NotFound();

        if (feature.IsBuiltIn)
            TempData["Error"] = "فیچر سیستمی قابل حذف نیست.";
        else
        {
            var planIds = await PlanIdsOfAsync(id); // قبل از حذف
            _db.Features.Remove(feature);
            await _db.SaveChangesAsync();
            await InvalidatePlansAsync(planIds);
            TempData["Success"] = "فیچر حذف شد.";
        }

        return RedirectToPage();
    }

    private Task<List<int>> PlanIdsOfAsync(int featureId) =>
        _db.PlanFeatures.Where(pf => pf.FeatureId == featureId)
                        .Select(pf => pf.PlanId).ToListAsync();

    private async Task InvalidatePlansAsync(List<int> planIds)
    {
        var tenantIds = await _db.Tenants
            .Where(t => planIds.Contains(t.PlanId))
            .Select(t => t.Id)
            .ToListAsync();

        foreach (var tenantId in tenantIds)
            _menuCache.Invalidate(tenantId.ToString());
    }
}
