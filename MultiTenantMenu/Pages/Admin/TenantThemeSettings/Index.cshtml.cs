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

        public async Task OnGetAsync(int? tenantId)
        {
            var query = _db.TenantThemeSettings
                .AsNoTracking()
                .Select(x => new TenantThemeSettingDto
                {
                    Id = x.Id,
                    TenantId = x.TenantId,
                    TenantName = x.Tenant.Name,
                    ThemeName = x.Tenant.Theme.Name,
                    PrimaryColor = x.PrimaryColor,
                    SecondaryColor = x.SecondaryColor,
                    GlassColor = x.GlassColor,
                    BackgroundColor = x.BackgroundColor,
                    FontFamily = x.FontFamily,
                    BackgroundImage = x.BackgroundImage,
                    DarkMode = x.DarkMode
                });

            if (tenantId.HasValue)
            {
                query = query.Where(x => x.TenantId == tenantId.Value);
            }

            Settings = await query.ToListAsync();
        }


        
    }

}
