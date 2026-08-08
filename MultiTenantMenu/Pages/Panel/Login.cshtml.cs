using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Panel;

public class LoginModel : PageModel
{
    private readonly TenantAuthService _auth;

    public string Error { get; set; }

    public LoginModel(TenantAuthService auth)
    {
        _auth = auth;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPost(string username, string password)
    {
        if (await _auth.LoginAsync(username, password))
            return RedirectToPage("Index");

        Error = "نام کاربری یا رمز عبور اشتباه است";
        return Page();
    }
}
