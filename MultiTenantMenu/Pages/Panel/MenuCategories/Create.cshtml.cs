using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuCategories
{
    
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;
        private readonly TenantMenuCache _menuCache;

        public List<MenuCategory> AllCategories { get; set; }

        public CreateModel(AppDbContext db, TenantContext tenant, TenantMenuCache menuCache)
        {
            _db = db;
            _tenant = tenant;
            _menuCache = menuCache;
        }

        public async Task OnGet()
        {
            var tid = _tenant.CurrentTenant.Id;
            AllCategories = await _db.MenuCategories
                .Where(c => c.TenantId == tid)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPost(string title, int? parentId,bool isActive,int sortOrder)
        {
            var tenantId = _tenant.CurrentTenant.Id;

            var menuCategory = new MenuCategory
            {
                Title = title,
                ParentId = parentId,
                TenantId = tenantId,
                IsActive = isActive,
                SortOrder = sortOrder
                 
            };

            _db.MenuCategories.Add(menuCategory);
            await _db.SaveChangesAsync();
            _menuCache.Invalidate(tenantId.ToString());

            return RedirectToPage("Index");
        }
    }

}
