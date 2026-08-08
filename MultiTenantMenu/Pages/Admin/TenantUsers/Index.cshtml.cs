using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.TenantUsers
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        public List<Data.Entities.TenantUser> TenantUsers { get; set; }
        public List<Data.Entities.Tenant> Tenants { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? FilterTenantId { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");


            Tenants = await _db.Tenants.IgnoreQueryFilters().ToListAsync();


            var query = _db.TenantUsers
                .IgnoreQueryFilters()
                .Include(u => u.Tenant)
                .AsQueryable();

            if (FilterTenantId.HasValue)
                query = query.Where(u => u.TenantId == FilterTenantId.Value);

            
                TenantUsers = await query.ToListAsync();

            


            return Page();
        }
    }
}
