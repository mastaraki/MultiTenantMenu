using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.TenantUsers
{
    public class DeleteModel : PageModel
    {
        private readonly AppDbContext _db;

        public DeleteModel(AppDbContext db)
        {
            _db = db;
        }

        public TenantUser UserItem { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");

            UserItem = await _db.TenantUsers
                                .Include(x => x.Tenant)
                                .FirstOrDefaultAsync(x => x.Id == id);

            if (UserItem == null)
                return NotFound();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");

            var user = await _db.TenantUsers.FindAsync(id);

            if (user == null)
                return NotFound();

            _db.TenantUsers.Remove(user);
            await _db.SaveChangesAsync();

            return RedirectToPage("Index");
        }
    }
}
