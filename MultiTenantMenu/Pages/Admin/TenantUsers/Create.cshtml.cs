using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.TenantUsers;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;

    public CreateModel(AppDbContext db)
    {
        _db = db;
    }

    public List<Data.Entities.Tenant> Tenants { get; set; }

    [BindProperty]
    public int TenantId { get; set; }

    [BindProperty]
    public string Username { get; set; }

    [BindProperty]
    public string Password { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (HttpContext.Session.GetString("AdminAuth") != "1")
            return RedirectToPage("/Admin/Login");

        Tenants = await _db.Tenants.ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = new TenantUser
        {
            TenantId = TenantId,
            Username = Username.Trim(),
            PasswordHash = HashPassword(Password.Trim()),
            IsActive = true
        };

        _db.TenantUsers.Add(user);
        await _db.SaveChangesAsync();
        return RedirectToPage("Index");
    }

    private string HashPassword(string input)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input)));
    }
}
