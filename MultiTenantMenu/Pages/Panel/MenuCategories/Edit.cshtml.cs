using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuCategories
{

    public class EditModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;
        private readonly TenantMenuCache _menuCache;

        public MenuCategory Category { get; set; }
        public List<MenuCategory> AllCategories { get; set; }

        public EditModel(AppDbContext db, TenantContext tenant, TenantMenuCache menuCache)
        {
            _db = db;
            _tenant = tenant;
            _menuCache = menuCache;
        }

        public async Task<IActionResult> OnGet(int id)
        {
            var tenantId = _tenant.CurrentTenant.Id;

            Category = await _db.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId);

            if (Category == null)
                return RedirectToPage("Index");

            AllCategories = await _db.MenuCategories
                .Where(c => c.TenantId == tenantId && c.Id != id)
                .ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPost(int id, string title, int? parentId, bool isActive, int sortOrder)
        {
            var tenantId = _tenant.CurrentTenant.Id;

            var category = await _db.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId);

            if (category == null)
                return RedirectToPage("Index");

            category.Title = title;
            category.ParentId = parentId;
            category.IsActive = isActive;
            category.SortOrder = sortOrder;

            await _db.SaveChangesAsync();
            _menuCache.Invalidate(tenantId.ToString());

            return RedirectToPage("Index");
        }
    }

}
