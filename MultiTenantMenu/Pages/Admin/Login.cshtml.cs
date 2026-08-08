using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin;

public class LoginModel : PageModel
{
    private readonly IAdminAuthService _auth;

    public LoginModel(IAdminAuthService auth)
    {
        _auth = auth;
    }

    [BindProperty]
    public string Username { get; set; }

    [BindProperty]
    public string Password { get; set; }

    public string? ErrorMessage { get; set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (_auth.Login(Username, Password))
        {
            HttpContext.Session.SetString("AdminAuth", "1");
            return RedirectToPage("/Admin/Index");
        }

        ErrorMessage = "نام کاربری یا رمز عبور اشتباه است.";
        return Page();
    }
}
