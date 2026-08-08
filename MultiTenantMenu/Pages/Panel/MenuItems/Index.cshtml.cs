using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuItems;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tanant;
    private readonly IMemoryCache _cache;

    public List<MenuItem> Items { get; set; }

    public IndexModel(AppDbContext db, TenantContext tanant, IMemoryCache cache)
    {
        _db = db;
        _tanant = tanant;
        _cache = cache;
    }

    public async Task OnGet()
    {
        var tanantId = _tanant.CurrentTenant.Id;

        var cacheKey = $"menu_{tanantId}";

        if (!_cache.TryGetValue(cacheKey, out List<MenuItem> cachedMenu))
        {
            // اگر داخل کش نبود => از دیتابیس بخوان
            Items = await _db.MenuItems
            .Where(m => m.TenantId == tanantId)
            .Include(m => m.MenuCategory)
            .OrderBy(m => m.SortOrder)
            .ToListAsync();

            // ذخیره در کش
            _cache.Set(cacheKey, cachedMenu,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });
        }

        Items = cachedMenu;



    }
}
