using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.ViewModels;

namespace MultiTenantMenu.Pages.Menu;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;
    private readonly OrderService _orders;

    public IndexModel(AppDbContext db, TenantMenuCache menuCache, OrderService orders)
    {
        _db = db;
        _menuCache = menuCache;
        _orders = orders;
    }

    public Data.Entities.Tenant? Tenant { get; private set; }
    public List<MenuCategory> Categories { get; private set; } = new();
    public MenuPageViewModel ViewModel { get; private set; } = new();

    private Data.Entities.Tenant? CurrentTenant =>
        HttpContext.Items["Tenant"] as Data.Entities.Tenant;

    public async Task OnGet(string? slug)
    {
        if (CurrentTenant is not { Id: var tenantId })
            return;

        var key = tenantId.ToString();

        ViewData["OrderOptions"] = await _menuCache.GetOrCreateAsync(
            key, "order-options", () => _orders.GetOptionsAsync(tenantId));

        var vm = await _menuCache.GetOrCreateAsync(
            key, "menu-vm", () => BuildViewModelAsync(tenantId));

        if (vm == null)
            return;

        ViewModel = vm;
        Tenant = vm.Tenant;
        Categories = vm.Categories;
    }

    public async Task<IActionResult> OnPostOrderAsync([FromBody] OrderRequest? request)
    {
        if (CurrentTenant is not { } tenant)
            return NotFound();

        if (request == null)
            return BadRequest(new { error = "اطلاعات سفارش معتبر نیست." });

        var result = await _orders.CreateAsync(tenant.Id, request);

        if (result.Order is not { } order)
            return BadRequest(new { error = result.Error });

        return new JsonResult(new
        {
            number = order.DailyNumber,
            total = order.TotalAmount,
            paymentPending = order.PaymentStatus == PaymentStatus.Pending
        });
    }

    private async Task<MenuPageViewModel?> BuildViewModelAsync(int tenantId)
    {
        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Theme)
                .ThenInclude(theme => theme.DefaultSetting)
            .Include(t => t.ThemeSetting)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return null;

        tenant.QrCodeImage = null; // در منو لازم نیست؛ کش سبک‌تر می‌شود

        // همه دسته‌های فعال، با یک کوئری
        var allCategories = await _db.MenuCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();

        // همه آیتم‌های فعال همراه مواد اولیه
        var allItems = await _db.MenuItems
            .IgnoreQueryFilters()
            .AsNoTrackingWithIdentityResolution()
            .Where(i => i.TenantId == tenantId && i.IsActive)
            .OrderBy(i => i.SortOrder)
            .Include(i => i.MenuItemIngredients)
                .ThenInclude(mi => mi.Ingredient)
            .AsSplitQuery()
            .ToListAsync();

        // ساخت درخت در حافظه
        var itemsByCategory = allItems.ToLookup(i => i.MenuCategoryId);
        var childrenByParent = allCategories.ToLookup(c => c.ParentId);
        var visibleItems = new List<MenuItem>();

        void Fill(MenuCategory category)
        {
            category.Items = itemsByCategory[category.Id].ToList();
            category.Children = childrenByParent[category.Id].ToList();
            visibleItems.AddRange(category.Items);

            foreach (var child in category.Children)
                Fill(child);
        }

        var roots = childrenByParent[null].ToList();
        roots.ForEach(Fill);

        return new MenuPageViewModel
        {
            Tenant = tenant,
            Theme = tenant.Theme,
            ThemeSetting = tenant.ThemeSetting,
            Categories = roots,
            Items = visibleItems
        };
    }
}
