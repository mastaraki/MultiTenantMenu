using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.ViewModels;

namespace MultiTenantMenu.Pages.Menu;

public class IndexModel : PageModel
{
    private readonly TenantMenuCache _menuCache;

    private readonly AppDbContext _db;

    public Data.Entities.Tenant? Tenant { get; private set; }
    public List<MenuCategory> Categories { get; private set; } = new();
    public MenuPageViewModel ViewModel { get; private set; } = new();

    public IndexModel(AppDbContext db, TenantMenuCache menuCache)
    {
        _db = db;
        _menuCache = menuCache;
    }

    public async Task OnGet(string? slug)
    {
        var tenantFromContext = HttpContext.Items["Tenant"] as Data.Entities.Tenant;
        if (tenantFromContext == null)
            return;

        var tenantId = tenantFromContext.Id;

        var vm = await _menuCache.GetOrCreateAsync(
       tenantId.ToString()!,
       "menu-vm",
            () => BuildViewModelAsync(tenantId));

        if (vm == null)
            return;

        ViewModel = vm;
        Tenant = vm.Tenant;
        Categories = vm.Categories;
    }

    private async Task<MenuPageViewModel?> BuildViewModelAsync(int tenantId)
    {
        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Theme)
            .Include(t => t.ThemeSetting)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return null;

        var categories = await _db.MenuCategories
            .Where(c => c.TenantId == tenant.Id && c.ParentId == null && c.IsActive)
            .OrderBy(c => c.SortOrder)
            // ۱. آیتم‌های فعال دسته‌های اصلی + مواد تشکیل‌دهنده
            .Include(c => c.Items.Where(i => i.IsActive).OrderBy(i => i.SortOrder))
                .ThenInclude(i => i.MenuItemIngredients)
                    .ThenInclude(mi => mi.Ingredient)
            // ۲. زیردسته‌های فعال
            .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
                .ThenInclude(ch => ch.Items.Where(i => i.IsActive).OrderBy(i => i.SortOrder))
                    .ThenInclude(i => i.MenuItemIngredients)
                        .ThenInclude(mi => mi.Ingredient)
            // ۳. فرزندان سطح بعدی زیردسته‌ها
            .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
                .ThenInclude(ch => ch.Children.Where(gch => gch.IsActive).OrderBy(gch => gch.SortOrder))
            .AsSplitQuery()
            .AsNoTracking()
            .ToListAsync();

        var items = categories
            .SelectMany(c => c.Items ?? Enumerable.Empty<MenuItem>())
            .Concat(categories
                .SelectMany(c => c.Children ?? Enumerable.Empty<MenuCategory>())
                .SelectMany(ch => ch.Items ?? Enumerable.Empty<MenuItem>()))
            .DistinctBy(i => i.Id)
            .ToList();

        return new MenuPageViewModel
        {
            Tenant = tenant,
            Theme = tenant.Theme,
            ThemeSetting = tenant.ThemeSetting,
            Categories = categories,
            Items = items
        };
    }

    //public async Task OnGet(string? slug)
    //{
    //    var tenantFromContext = HttpContext.Items["Tenant"] as Data.Entities.Tenant;
    //    if (tenantFromContext == null)
    //        return;

    //    Tenant = await _db.Tenants
    //        .AsNoTracking()
    //        .Include(t => t.Theme)
    //        .Include(t => t.ThemeSetting)
    //        .FirstOrDefaultAsync(t => t.Id == tenantFromContext.Id);

    //    if (Tenant == null)
    //        return;

    //    Categories = await _db.MenuCategories
    //        .Where(c => c.TenantId == Tenant.Id && c.ParentId == null && c.IsActive)
    //        .OrderBy(c => c.SortOrder)
    //        // ۱. آیتم‌های فعال دسته‌های اصلی + مواد تشکیل‌دهنده فعال
    //        .Include(c => c.Items.Where(i => i.IsActive).OrderBy(i => i.SortOrder))
    //            .ThenInclude(i => i.MenuItemIngredients)
    //                .ThenInclude(mi => mi.Ingredient)
    //        // ۲. زیردسته‌های فعال
    //        .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
    //            .ThenInclude(ch => ch.Items.Where(i => i.IsActive).OrderBy(i => i.SortOrder))
    //                .ThenInclude(i => i.MenuItemIngredients)
    //                    .ThenInclude(mi => mi.Ingredient)
    //        // ۳. فرزندان سطح بعدی زیردسته‌ها (در صورت وجود)
    //        .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
    //            .ThenInclude(ch => ch.Children.Where(gch => gch.IsActive).OrderBy(gch => gch.SortOrder))
    //        .AsSplitQuery() // بهینه‌سازی سرعت و جلوگیری از کراس‌جوین‌های حجیم
    //        .AsNoTracking()
    //        .ToListAsync();

    //    // تجمیع کلیه آیتم‌های دسته‌های اصلی و زیردسته‌ها بدون خطر تکرار
    //    var items = Categories
    //        .SelectMany(c => c.Items ?? Enumerable.Empty<MenuItem>())
    //        .Concat(
    //            Categories
    //                .SelectMany(c => c.Children ?? Enumerable.Empty<MenuCategory>())
    //                .SelectMany(ch => ch.Items ?? Enumerable.Empty<MenuItem>())
    //        )
    //        .DistinctBy(i => i.Id)
    //        .ToList();

    //    ViewModel = new MenuPageViewModel
    //    {
    //        Tenant = Tenant,
    //        Theme = Tenant.Theme,
    //        ThemeSetting = Tenant.ThemeSetting,
    //        Categories = Categories,
    //        Items = items
    //    };
    //}
}
