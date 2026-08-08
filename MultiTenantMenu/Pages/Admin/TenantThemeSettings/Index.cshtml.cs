using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.TenantThemeSettings;

namespace MultiTenantMenu.Pages.Admin.TenantThemeSettings
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        public List<TenantThemeSettingDto> Settings { get; set; }

        public async Task OnGetAsync()
        {
            Settings = await _db.TenantThemeSettings
                .Include(x => x.Tenant)
                //.Include(x => x.Theme)
                .Select(x => new TenantThemeSettingDto
                {
                    Id = x.Id,
                    TenantId = x.TenantId,
                    TenantName = x.Tenant.Name,

                    //ThemeId = x.ThemeId,
                    ThemeName = x.Tenant.Theme.Name,

                    PrimaryColor = x.PrimaryColor,
                    SecondaryColor = x.SecondaryColor,
                    BackgroundColor = x.BackgroundColor,

                    FontFamily = x.FontFamily,
                    BackgroundImage = x.BackgroundImage,

                    DarkMode = x.DarkMode
                })
                .ToListAsync();
        }
    }

}
