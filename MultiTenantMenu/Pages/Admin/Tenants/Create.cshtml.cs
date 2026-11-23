using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Helpers;
using System.Threading.Tasks;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    [BindProperty]
    public TenantCreateDto TenantDto { get; set; } = new();

   // public List<string> ThemeList { get; set; } = new();
    public SelectList ThemeList { get; set; }

    public CreateModel(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> OnGet()
    {
        //ThemeList = ThemeConstants.All;

        ThemeList = new SelectList(await _db.Themes.Where(t => t.IsActive).ToListAsync(), "Id", "Name");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
            return Page();
        }

        // ۱) بررسی تم انتخابی و دریافت تنظیمات پیش‌فرض آن
        var theme = await _db.Themes
            .AsNoTracking()
            .Include(x => x.DefaultSetting)
            .FirstOrDefaultAsync(x => x.Id == TenantDto.ThemeId && x.IsActive);

        if (theme is null)
        {
            ModelState.AddModelError("TenantDto.ThemeId", "تم انتخاب‌شده معتبر یا فعال نیست.");
            TempData["Error"] = "تم انتخاب‌شده معتبر نیست.";
            return Page();
        }

        var defaultSetting = theme.DefaultSetting;


        // 1) ابتدا Tenant را بسازیم تا Id بگیریم
        var tenant = new Data.Entities.Tenant
        {
            Name = TenantDto.Name,
            Subdomain = TenantDto.Subdomain,
            CustomDomain = TenantDto.CustomDomain,
            Slug = TenantDto.Slug,
            Phone = TenantDto.Phone,
            Address = TenantDto.Address,
            Instagram = TenantDto.Instagram,
            Telegram = TenantDto.Telegram,
            WhatsApp = TenantDto.WhatsApp,
            WebSite = TenantDto.Website,
            Description = TenantDto.Description,
            IsActive = TenantDto.IsActive,
            ThemeId = TenantDto.ThemeId,
            WorkingTimesJson = TenantDto.WorkingTimesJson,

            // کپی مقادیر پیش‌فرض تم در تنظیمات این تننت
            ThemeSetting = new Data.Entities.TenantThemeSetting
            {
                PrimaryColor = defaultSetting?.PrimaryColor,
                SecondaryColor = defaultSetting?.SecondaryColor,
                BackgroundColor = defaultSetting?.BackgroundColor,
                CardColor = defaultSetting?.CardColor,
                FontFamily = defaultSetting?.FontFamily,
                BackgroundImage = defaultSetting?.BackgroundImage,
                DarkMode = defaultSetting?.DarkMode ?? theme.IsDark,
                CustomCss = defaultSetting?.CustomCss
            }

        };

        string? savedFilePath = null;

        // استفاده از تراکنش برای تضمین این‌که اگر آپلود یا ثبت ستینگ به خطا خورد، تننت ناقص ایجاد نشود
        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            // ۳) ثبت تننت و تنظیمات تم آن (EF Core هر دو را هم‌زمان ثبت می‌کند و Id تننت مقدار می‌گیرد)
            _db.Tenants.Add(tenant);
            await _db.SaveChangesAsync();
            // ۴) آپلود تصویر (در صورت ارسال)
            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
            {
                string folder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "tenants",
                    tenant.Id.ToString()
                );

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
                savedFilePath = Path.Combine(folder, fileName);

                await using (var stream = new FileStream(savedFilePath, FileMode.Create))
                {
                    await TenantDto.Image.CopyToAsync(stream);
                }

                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
                await _db.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            TempData["Success"] = "اطلاعات با موفقیت ثبت گردید.";
            return RedirectToPage("Index");
        }


        catch
        {
            await transaction.RollbackAsync();

            // در صورت بروز هر خطایی، اگر فایل آپلود شده باشد پاک می‌شود تا فایل هرز نماند
            if (savedFilePath != null && System.IO.File.Exists(savedFilePath))
            {
                System.IO.File.Delete(savedFilePath);
            }

            throw;
        }
     
    }
}
