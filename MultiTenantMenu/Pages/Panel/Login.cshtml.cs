using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Panel;

public class LoginModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly OtpService _otp;

    public LoginModel(AppDbContext db, OtpService otp)
    {
        _db = db;
        _otp = otp;
    }

    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string? Code { get; set; }

    public bool CodeSent { get; private set; }
    public string? Error { get; private set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostSendAsync()
    {
        var phone = OtpService.Normalize(Phone);

        if (phone == null) return Fail("شماره موبایل معتبر نیست.");

               

        // پنل تننت جاری ندارد، پس فیلتر سراسری نادیده گرفته می‌شود
        var exists = await _db.TenantUsers.IgnoreQueryFilters()
            .AnyAsync(u => u.PhoneNumber == phone && u.IsActive && u.Tenant.IsActive);

        // برای شماره ناشناس پیامک نمی‌فرستیم، ولی ظاهر صفحه فرقی نمی‌کند
        if (exists && await _otp.SendAsync("panel", phone) is { } error)
            return Fail(error, codeSent: true);

        ModelState.Clear();
        Phone = phone;
        CodeSent = true;
        return Page();
    }

    public async Task<IActionResult> OnPostVerifyAsync()
    {
        var phone = OtpService.Normalize(Phone);
        if (phone == null || !_otp.Verify("panel", phone, Code))
            return Fail("کد اشتباه یا منقضی شده است.", codeSent: true);

        var user = await _db.TenantUsers.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone && u.IsActive && u.Tenant.IsActive);

        if (user == null) return Fail("ورود ممکن نیست.");

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("TenantUserId", user.Id);
        return Redirect("/panel/orders");
    }

    private IActionResult Fail(string message, bool codeSent = false)
    {
        Error = message;
        CodeSent = codeSent;
        return Page();
    }
}