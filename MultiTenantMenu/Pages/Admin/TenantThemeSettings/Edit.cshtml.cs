using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.TenantThemeSettings;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Pages.Admin.TenantThemeSettings
{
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
        public EditTenantThemeSettingDto Input { get; set; } = new();

        public SelectList TenantList { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var setting = await _db.TenantThemeSettings
                .Include(x => x.Tenant)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (setting == null)
                return NotFound();

            var tenants = await _db.Tenants.ToListAsync();
            TenantList = new SelectList(tenants, "Id", "Name", setting.TenantId);

            Input = new EditTenantThemeSettingDto
            {
                Id = setting.Id,
                TenantId = setting.TenantId,
                PrimaryColor = setting.PrimaryColor,
                SecondaryColor = setting.SecondaryColor,
                BackgroundColor = setting.BackgroundColor,
                CardColor = setting.CardColor,
                FontFamily = setting.FontFamily,
                DarkMode = setting.DarkMode,
                ExistingBackgroundImage = setting.BackgroundImage
            };

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                var tenants = await _db.Tenants.ToListAsync();
                TenantList = new SelectList(tenants, "Id", "Name", Input.TenantId);
                return Page();
            }

            var setting = await _db.TenantThemeSettings
                .FirstOrDefaultAsync(x => x.Id == Input.Id);

            if (setting == null)
                return NotFound();

            setting.PrimaryColor = Input.PrimaryColor;
            setting.SecondaryColor = Input.SecondaryColor;
            setting.BackgroundColor = Input.BackgroundColor;
            setting.CardColor = Input.CardColor;
            setting.FontFamily = Input.FontFamily;
            setting.DarkMode = Input.DarkMode;

            if (Input.BackgroundImageFile != null)
            {
                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "themes");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                // حذف تصویر قبلی
                if (!string.IsNullOrEmpty(setting.BackgroundImage))
                {
                    var oldFilePath = Path.Combine(_env.WebRootPath, setting.BackgroundImage.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                string fileName = Guid.NewGuid() + "_" + Input.BackgroundImageFile.FileName;
                string filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await Input.BackgroundImageFile.CopyToAsync(stream);
                }

                setting.BackgroundImage = "/uploads/themes/" + fileName;
            }

            await _db.SaveChangesAsync();
            _menuCache.Invalidate(setting.TenantId.ToString());



            return RedirectToPage("./Index");
        }


        public async Task<IActionResult> OnPostResetToThemeDefaultAsync(int id)
        {
            var tenantThemeSetting = await _db.TenantThemeSettings
                .Include(x => x.Tenant)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (tenantThemeSetting is null)
            {
                return NotFound();
            }

            var defaultSetting = await _db.ThemeDefaultSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ThemeId == tenantThemeSetting.Tenant.ThemeId);

            if (defaultSetting is null)
            {
                TempData["ErrorMessage"] = "برای تم انتخاب‌شده، تنظیمات پیش‌فرضی پیدا نشد.";
                return RedirectToPage(new { id });
            }

            tenantThemeSetting.PrimaryColor = defaultSetting.PrimaryColor;
            tenantThemeSetting.SecondaryColor = defaultSetting.SecondaryColor;
            tenantThemeSetting.BackgroundColor = defaultSetting.BackgroundColor;
            tenantThemeSetting.CardColor = defaultSetting.CardColor;
            tenantThemeSetting.FontFamily = defaultSetting.FontFamily;
            tenantThemeSetting.DarkMode = defaultSetting.DarkMode;

            // تصویر پس‌زمینه فعلی عمداً حفظ می‌شود.
            // اگر در ThemeDefaultSetting پراپرتی BackgroundImage دارید و می‌خواهید
            // تصویر هم ریست شود، خط زیر را فعال و نام پراپرتی را مطابق Entity خودتان تنظیم کنید:
            // tenantThemeSetting.BackgroundImage = defaultSetting.BackgroundImage;

            await _db.SaveChangesAsync();

            _menuCache.Invalidate(tenantThemeSetting.TenantId.ToString());

            TempData["SuccessMessage"] = "تنظیمات تم با مقادیر پیش‌فرض تم پایه جایگزین شد.";

            return RedirectToPage(new { id });
        }

    }

}
