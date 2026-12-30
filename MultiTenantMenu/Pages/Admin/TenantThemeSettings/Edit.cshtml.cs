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
        private readonly MenuImageStorageService _imageStorage;

        public EditModel(
            AppDbContext db,
            IWebHostEnvironment env,
            TenantMenuCache menuCache,
            MenuImageStorageService imageStorage)
        {
            _db = db;
            _env = env;
            _menuCache = menuCache;
            _imageStorage = imageStorage;
        }

        [BindProperty]
        public EditTenantThemeSettingDto Input { get; set; } = new();

        public SelectList TenantList { get; set; }
        public string? ThemeName { get; set; }
        public string? TenantSlug { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var setting = await _db.TenantThemeSettings
                .Include(x => x.Tenant)
                    .ThenInclude(x => x.Theme)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (setting == null)
                return NotFound();

            var tenants = await _db.Tenants.ToListAsync();
            TenantList = new SelectList(tenants, "Id", "Name", setting.TenantId);
            ThemeName = setting.Tenant.Theme.Name;
            TenantSlug = setting.Tenant.Slug;

            Input = new EditTenantThemeSettingDto
            {
                Id = setting.Id,
                TenantId = setting.TenantId,
                PrimaryColor = setting.PrimaryColor,
                SecondaryColor = setting.SecondaryColor,
                GlassColor = setting.GlassColor,
                PrimaryFontColor = setting.PrimaryFontColor,
                SecondaryFontColor = setting.SecondaryFontColor,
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
                ThemeName = await _db.Tenants
                    .Where(x => x.Id == Input.TenantId)
                    .Select(x => x.Theme.Name)
                    .FirstOrDefaultAsync();
                TenantSlug = await _db.Tenants
                    .Where(x => x.Id == Input.TenantId)
                    .Select(x => x.Slug)
                    .FirstOrDefaultAsync();
                return Page();
            }

            try
            {
                _imageStorage.ValidateMaximumSize(Input.BackgroundImageFile);
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError("Input.BackgroundImageFile", ex.Message);
                var tenants = await _db.Tenants.ToListAsync();
                TenantList = new SelectList(tenants, "Id", "Name", Input.TenantId);
                ThemeName = await _db.Tenants
                    .Where(x => x.Id == Input.TenantId)
                    .Select(x => x.Theme.Name)
                    .FirstOrDefaultAsync();
                TenantSlug = await _db.Tenants
                    .Where(x => x.Id == Input.TenantId)
                    .Select(x => x.Slug)
                    .FirstOrDefaultAsync();
                return Page();
            }

            var setting = await _db.TenantThemeSettings
                .FirstOrDefaultAsync(x => x.Id == Input.Id);

            if (setting == null)
                return NotFound();

            setting.PrimaryColor = Input.PrimaryColor;
            setting.SecondaryColor = Input.SecondaryColor;
            setting.GlassColor = Input.GlassColor;
            setting.PrimaryFontColor = Input.PrimaryFontColor;
            setting.SecondaryFontColor = Input.SecondaryFontColor;
            setting.BackgroundColor = Input.BackgroundColor;
            setting.CardColor = Input.CardColor;
            setting.FontFamily = Input.FontFamily;
            setting.DarkMode = Input.DarkMode;

            string? previousBackgroundImage = null;
            if (Input.BackgroundImageFile is { Length: > 0 })
            {
                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "themes");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                previousBackgroundImage = setting.BackgroundImage;
                string fileName = Guid.NewGuid() + "_" + Path.GetFileName(Input.BackgroundImageFile.FileName);
                string filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await Input.BackgroundImageFile.CopyToAsync(stream);
                }

                setting.BackgroundImage = "/uploads/themes/" + fileName;
            }
            else if (Input.RemoveBackgroundImage && !string.IsNullOrWhiteSpace(setting.BackgroundImage))
            {
                previousBackgroundImage = setting.BackgroundImage;
                setting.BackgroundImage = null;
            }

            await _db.SaveChangesAsync();
            DeleteUploadedBackgroundImage(previousBackgroundImage);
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
            tenantThemeSetting.GlassColor = defaultSetting.GlassColor;
            tenantThemeSetting.PrimaryFontColor = defaultSetting.PrimaryFontColor;
            tenantThemeSetting.SecondaryFontColor = defaultSetting.SecondaryFontColor;
            tenantThemeSetting.BackgroundColor = defaultSetting.BackgroundColor;
            tenantThemeSetting.CardColor = defaultSetting.CardColor;
            tenantThemeSetting.FontFamily = defaultSetting.FontFamily;
            tenantThemeSetting.BackgroundImage = defaultSetting.BackgroundImage;
            tenantThemeSetting.DarkMode = defaultSetting.DarkMode;
            tenantThemeSetting.CustomCss = defaultSetting.CustomCss;

            await _db.SaveChangesAsync();

            _menuCache.Invalidate(tenantThemeSetting.TenantId.ToString());

            TempData["SuccessMessage"] = "تنظیمات تم با مقادیر پیش‌فرض تم پایه جایگزین شد.";

            return RedirectToPage(new { id });
        }

        private void DeleteUploadedBackgroundImage(string? imageUrl)
        {
            const string uploadsUrlPrefix = "/uploads/themes/";
            if (string.IsNullOrWhiteSpace(imageUrl) ||
                !imageUrl.StartsWith(uploadsUrlPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = imageUrl[uploadsUrlPrefix.Length..];
            if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or ".." ||
                !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            {
                return;
            }

            var uploadsFolder = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "themes"));
            var oldFilePath = Path.GetFullPath(Path.Combine(uploadsFolder, fileName));
            var relativePath = Path.GetRelativePath(uploadsFolder, oldFilePath);
            if (relativePath == ".." ||
                relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                Path.IsPathRooted(relativePath))
            {
                return;
            }

            if (System.IO.File.Exists(oldFilePath))
            {
                System.IO.File.Delete(oldFilePath);
            }
        }

    }

}
