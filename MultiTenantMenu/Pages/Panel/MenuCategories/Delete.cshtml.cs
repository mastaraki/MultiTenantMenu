using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuCategories
{
   

    public class DeleteModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;
        private readonly TenantMenuCache _menuCache;

        public MenuCategory Category { get; set; }

        public DeleteModel(AppDbContext db, TenantContext tenant, TenantMenuCache menuCache)
        {
            _db = db;
            _tenant = tenant;
            _menuCache = menuCache;
        }

        public async Task<IActionResult> OnGet(int id)
        {
            var tanantid = _tenant.CurrentTenant.Id;

            Category = await _db.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tanantid);

            if (Category == null)
                return RedirectToPage("Index");

            return Page();
        }

        public async Task<IActionResult> OnPost(int id)
        {
            var tenantId = _tenant.CurrentTenant.Id;

            var category = await _db.MenuCategories
                .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId);

            if (category == null)
                return RedirectToPage("Index");

            // حذف زیرمجموعه‌ها نیز لازم است — cascade
            var childs = await _db.MenuCategories
                .Where(c => c.ParentId == id)
                .ToListAsync();

            _db.MenuCategories.RemoveRange(childs);
            _db.MenuCategories.Remove(category);

            await _db.SaveChangesAsync();
            _menuCache.Invalidate(tenantId.ToString());

            return RedirectToPage("Index");
        }
    }

}
