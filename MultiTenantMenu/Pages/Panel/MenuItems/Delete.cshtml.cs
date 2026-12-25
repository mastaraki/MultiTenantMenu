using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuItems;

public class DeleteModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly IMemoryCache _cache;
    private readonly TenantMenuCache _menuCache;

    public MultiTenantMenu.Data.Entities.MenuItem Item { get; set; }

    public DeleteModel(AppDbContext db, TenantContext tenant, IMemoryCache cache, TenantMenuCache menuCache)
    {
        _db = db;
        _tenant = tenant;
        _cache = cache;
        _menuCache = menuCache;
    }

    public async Task<IActionResult> OnGet(int id)
    {
        var tanantId = _tenant.CurrentTenant.Id;

        Item = await _db.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tanantId);

        if (Item == null)
            return RedirectToPage("Index");

        return Page();
    }

    public async Task<IActionResult> OnPost(int id)
    {
        var tanantId = _tenant.CurrentTenant.Id;

        var item = await _db.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tanantId);

        if (item == null)
            return RedirectToPage("Index");

        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync();
        _menuCache.Invalidate(tanantId.ToString());

        _cache.Remove($"menu_{_tenant.CurrentTenant.Id}");


        return RedirectToPage("Index");
    }
}
