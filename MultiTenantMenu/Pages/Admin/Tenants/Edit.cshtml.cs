using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly TenantMenuCache _menuCache;


    public EditModel(AppDbContext db, IWebHostEnvironment env, TenantMenuCache menuCache)
    {
        _db = db;
        _env = env;
        _menuCache = menuCache;
    }

    [BindProperty]
    public TenantEditDto TenantDto { get; set; } = new();

    public SelectList ThemeList { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tenant = await _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (tenant == null)
        {
            TempData["Error"] = "تننت مورد نظر یافت نشد.";
            return RedirectToPage("./Index");
        }

        TenantDto = MapToDto(tenant);
        await LoadThemesAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید.";
            await LoadThemesAsync();
            return Page();
        }

        // ۱. دریافت تننت به همراه تنظیمات تم فعلی آن
        var tenant = await _db.Tenants
            .Include(t => t.ThemeSetting)
            .FirstOrDefaultAsync(x => x.Id == TenantDto.Id);

        if (tenant == null)
        {
            TempData["Error"] = "تننت یافت نشد.";
            return RedirectToPage("./Index");
        }

        // ۲. بررسی تغییر تم
        if (tenant.ThemeId != TenantDto.ThemeId)
        {
            var newTheme = await _db.Themes
                .AsNoTracking()
                .Include(t => t.DefaultSetting)
                .FirstOrDefaultAsync(t => t.Id == TenantDto.ThemeId && t.IsActive);

            if (newTheme == null)
            {
                ModelState.AddModelError("TenantDto.ThemeId", "تم انتخاب‌شده معتبر یا فعال نیست.");
                await LoadThemesAsync();
                return Page();
            }

            // بازنویسی تنظیمات با تم جدید
            var defaults = newTheme.DefaultSetting;
            if (tenant.ThemeSetting == null)
            {
                tenant.ThemeSetting = new Data.Entities.TenantThemeSetting
                {
                    TenantId = tenant.Id
                };
            }

            tenant.ThemeSetting.PrimaryColor = defaults?.PrimaryColor;
            tenant.ThemeSetting.SecondaryColor = defaults?.SecondaryColor;
            tenant.ThemeSetting.BackgroundColor = defaults?.BackgroundColor;
            tenant.ThemeSetting.CardColor = defaults?.CardColor;
            tenant.ThemeSetting.FontFamily = defaults?.FontFamily;
            tenant.ThemeSetting.BackgroundImage = defaults?.BackgroundImage;
            tenant.ThemeSetting.DarkMode = defaults?.DarkMode ?? newTheme.IsDark;
            tenant.ThemeSetting.CustomCss = defaults?.CustomCss;

            tenant.ThemeId = newTheme.Id;
        }

        // ۳. به‌روزرسانی سایر مشخصات متنی
        UpdateEntity(tenant);

        // ۴. مدیریت تصویر و تراکنش
        string? newUploadedFilePath = null;
        string? oldFilePathToDelete = null;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
            {
                string folder = Path.Combine(_env.WebRootPath, "uploads", "tenants", tenant.Id.ToString());
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
                newUploadedFilePath = Path.Combine(folder, fileName);

                await using (var stream = new FileStream(newUploadedFilePath, FileMode.Create))
                {
                    await TenantDto.Image.CopyToAsync(stream);
                }

                // ثبت مسیر فایل قبلی جهت حذف پس از اطمینان از موفقیت تراکنش
                if (!string.IsNullOrEmpty(tenant.ImagePath))
                {
                    oldFilePathToDelete = Path.Combine(_env.WebRootPath, tenant.ImagePath.TrimStart('/'));
                }

                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
            _menuCache.Invalidate(tenant.Id.ToString());

            // حذف عکس قدیمی فقط در صورتی که دیتابیس با موفقیت ثبت شد
            if (oldFilePathToDelete != null && System.IO.File.Exists(oldFilePathToDelete))
            {
                System.IO.File.Delete(oldFilePathToDelete);
            }

            TempData["Success"] = "تغییرات با موفقیت ذخیره شد.";
            return RedirectToPage("./Index");
        }
        catch
        {
            await transaction.RollbackAsync();

            // در صورت ارور دیتابیس، فایل جدید آپلود شده پاک شود
            if (newUploadedFilePath != null && System.IO.File.Exists(newUploadedFilePath))
            {
                System.IO.File.Delete(newUploadedFilePath);
            }

            throw;
        }
    }

    private async Task LoadThemesAsync()
    {
        ThemeList = new SelectList(
            await _db.Themes.Where(t => t.IsActive).AsNoTracking().ToListAsync(),
            "Id",
            "Name",
            TenantDto.ThemeId
        );
    }

    private static TenantEditDto MapToDto(Data.Entities.Tenant tenant)
    {
        return new TenantEditDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Slug = tenant.Slug,
            Subdomain = tenant.Subdomain,
            CustomDomain = tenant.CustomDomain,
            Website = tenant.WebSite,
            Instagram = tenant.Instagram,
            Telegram = tenant.Telegram,
            WhatsApp = tenant.WhatsApp,
            Phone = tenant.Phone,
            Address = tenant.Address,
            Description = tenant.Description,
            ThemeId = tenant.ThemeId,
            IsActive = tenant.IsActive,
            WorkingTimesJson = tenant.WorkingTimesJson,
            CurrentImage = tenant.ImagePath
        };
    }

    private void UpdateEntity(Data.Entities.Tenant tenant)
    {
        tenant.Name = TenantDto.Name;
        tenant.Slug = TenantDto.Slug;
        tenant.Subdomain = TenantDto.Subdomain;
        tenant.CustomDomain = TenantDto.CustomDomain;
        tenant.WebSite = TenantDto.Website;
        tenant.Instagram = TenantDto.Instagram;
        tenant.Telegram = TenantDto.Telegram;
        tenant.Phone = TenantDto.Phone;
        tenant.Address = TenantDto.Address;
        tenant.WhatsApp = TenantDto.WhatsApp;
        tenant.WorkingTimesJson = TenantDto.WorkingTimesJson;
        tenant.Description = TenantDto.Description;
        tenant.IsActive = TenantDto.IsActive;
        // ThemeId در خود متد OnPost مدیریت شد تا تغییرات تم بررسی شود
    }
}
