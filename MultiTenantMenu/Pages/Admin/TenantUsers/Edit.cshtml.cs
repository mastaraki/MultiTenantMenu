using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.TenantUsers
{
    public class EditModel : PageModel
    {
        private readonly AppDbContext _db;

        public EditModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public TenantUser UserItem { get; set; }

        public List<Data.Entities.Tenant> Tenants { get; set; }

        [BindProperty]
        public string? NewPassword { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");

            UserItem = await _db.TenantUsers.Include(x => x.Tenant).FirstOrDefaultAsync(x => x.Id == id);

            if (UserItem == null)
                return NotFound();

            Tenants = await _db.Tenants.ToListAsync();

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");

            var user = await _db.TenantUsers.FindAsync(UserItem.Id);

            if (user == null)
                return NotFound();

            user.Username = UserItem.Username;
            user.TenantId = UserItem.TenantId;
            user.IsActive = UserItem.IsActive;

            if (!string.IsNullOrWhiteSpace(NewPassword))
                user.PasswordHash = HashPassword(NewPassword.Trim());

            await _db.SaveChangesAsync();

            return RedirectToPage("Index");
        }

        private string HashPassword(string input)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input)));
        }
    }
}
