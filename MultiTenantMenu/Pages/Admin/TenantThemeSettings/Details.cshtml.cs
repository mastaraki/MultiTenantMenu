using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.TenantThemeSettings;

namespace MultiTenantMenu.Pages.Admin.TenantThemeSettings
{
    public class DetailsModel : PageModel
    {
        private readonly AppDbContext _db;

        public DetailsModel(AppDbContext db)
        {
            _db = db;
        }

        public DetailsTenantThemeSettingDto ThemeSettingDto { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var themeSetting = await _db.TenantThemeSettings
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new DetailsTenantThemeSettingDto
                {
                    Id = x.Id,
                    TenantId = x.TenantId,
                    TenantName = x.Tenant.Name,
                    ThemeName = x.Tenant.Theme.Name,
                    TenantSlug = x.Tenant.Slug,

                    PrimaryColor = x.PrimaryColor,
                    SecondaryColor = x.SecondaryColor,
                    GlassColor = x.GlassColor,
                    PrimaryFontColor = x.PrimaryFontColor,
                    SecondaryFontColor = x.SecondaryFontColor,
                    BackgroundColor = x.BackgroundColor,
                    CardColor = x.CardColor,

                    FontFamily = x.FontFamily,
                    BackgroundImage = x.BackgroundImage,
                    DarkMode = x.DarkMode
                })
                .FirstOrDefaultAsync();

            if (themeSetting is null)
            {
                return NotFound();
            }

            ThemeSettingDto = themeSetting;

            return Page();
        }

    }
}
