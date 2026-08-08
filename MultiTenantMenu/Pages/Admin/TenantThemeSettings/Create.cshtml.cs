using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.TenantThemeSettings;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.TenantThemeSettings
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public CreateModel(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [BindProperty]
        public CreateTenantThemeSettingDto Input { get; set; } = new();

        public SelectList TenantList { get; set; }
        public SelectList ThemeList { get; set; }

        public async Task OnGetAsync()
        {
           // var tenants = await _db.Tenants.Where(t => !_db.TenantThemeSettings.Any(s => s.TenantId == t.Id)).ToListAsync();

            var tenants = await _db.Tenants.ToListAsync();
            TenantList = new SelectList(tenants, "Id", "Name");
            ThemeList = new SelectList(await _db.Themes.Where(t => t.IsActive).ToListAsync(), "Id", "Name");
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var setting = new TenantThemeSetting
            {
                TenantId = Input.TenantId,
                //ThemeId = Input.ThemeId,
                PrimaryColor = Input.PrimaryColor,
                SecondaryColor = Input.SecondaryColor,
                BackgroundColor = Input.BackgroundColor,
                CardColor = Input.CardColor,
                FontFamily = Input.FontFamily,
                DarkMode = Input.DarkMode
            };

            if (Input.BackgroundImageFile != null)
            {
                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "themes");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                string fileName = Guid.NewGuid().ToString() + "_" + Input.BackgroundImageFile.FileName;
                string filePath = Path.Combine(uploadsFolder, fileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await Input.BackgroundImageFile.CopyToAsync(fileStream);
                }
                setting.BackgroundImage = "/uploads/themes/" + fileName;
            }

            _db.TenantThemeSettings.Add(setting);
            await _db.SaveChangesAsync();

            return RedirectToPage("./Index");
        }
    }

}
