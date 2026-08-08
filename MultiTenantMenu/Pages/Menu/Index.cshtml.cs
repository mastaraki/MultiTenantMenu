using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.ViewModels;

namespace MultiTenantMenu.Pages.Menu;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public Data.Entities.Tenant? Tenant { get; private set; }
    public List<MenuCategory> Categories { get; private set; } = new();
    public MenuPageViewModel ViewModel { get; private set; } = new();

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public async Task OnGet(string? slug)
    {
        var tenantFromContext = HttpContext.Items["Tenant"] as Data.Entities.Tenant;
        if (tenantFromContext == null)
            return;

        Tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Theme)
            .Include(ts=>ts.ThemeSetting)
            .FirstOrDefaultAsync(t => t.Id == tenantFromContext.Id);

        if (Tenant == null)
            return;

        Categories = await _db.MenuCategories
            .Where(c => c.TenantId == Tenant.Id && c.ParentId == null && c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Include(c => c.Items)
            .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
                .ThenInclude(ch => ch.Items)
            .Include(c => c.Children.Where(ch => ch.IsActive).OrderBy(ch => ch.SortOrder))
                .ThenInclude(ch => ch.Children)
            .AsNoTracking()
            .ToListAsync();

        var items = Categories
            .SelectMany(c => c.Items ?? Enumerable.Empty<MenuItem>())
            .Concat(Categories.SelectMany(c => c.Children ?? Enumerable.Empty<MenuCategory>())
                              .SelectMany(ch => ch.Items ?? Enumerable.Empty<MenuItem>()))
            .ToList();

        ViewModel = new MenuPageViewModel
        {
            Tenant = Tenant,
            Theme = Tenant.Theme,
            ThemeSetting = Tenant.ThemeSetting,
            Categories = Categories,
            Items = items
        };
    }
}
