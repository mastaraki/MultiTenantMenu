using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuCategories
{  

    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly TenantContext _tenant;

        public List<MenuCategory> Tree { get; set; }

        public IndexModel(AppDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        public async Task OnGet()
        {
            var tenantId = _tenant.CurrentTenant.Id;

            var all = await _db.MenuCategories
                .Where(c => c.TenantId == tenantId)
                .ToListAsync();

            Tree = BuildTree(all);
        }

        private List<MenuCategory> BuildTree(List<MenuCategory> items)
        {
            var lookup = items.ToLookup(c => c.ParentId);

            List<MenuCategory> Build(int? parentId)
            {
                return lookup[parentId]
                    .Select(c =>
                    {
                        c.Children = Build(c.Id);
                        return c;
                    })
                    .ToList();
            }

            return Build(null); // root categories
        }

        public string RenderCategoryTree(MenuCategory cat)
        {
            var html = $"<li>{cat.Title} " +
                       $"[<a href='/Panel/Categories/Edit?id={cat.Id}'>ویرایش</a> | " +
                       $"<a href='/Panel/Categories/Delete?id={cat.Id}'>حذف</a>]";

            if (cat.Children.Any())
            {
                html += "<ul>";
                foreach (var child in cat.Children)
                    html += RenderCategoryTree(child);
                html += "</ul>";
            }

            html += "</li>";

            return html;
        }
    }

}
