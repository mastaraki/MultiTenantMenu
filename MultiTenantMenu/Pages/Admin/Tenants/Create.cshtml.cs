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
        //ThemeList = ThemeConstants.All;

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
            return Page();
        }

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
            
        };

        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(); // اینجا tenant.Id تولید می‌شود

        // 2) آپلود عکس (اختیاری)
        if (TenantDto.Image != null && TenantDto.Image.Length > 0)
        {
            // مسیر: wwwroot/uploads/tenants/{tenantId}
            string folder = Path.Combine(
                _env.WebRootPath,
                "uploads",
                "tenants",
                tenant.Id.ToString()
            );

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string fileName = Guid.NewGuid() + Path.GetExtension(TenantDto.Image.FileName);
            string filePath = Path.Combine(folder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await TenantDto.Image.CopyToAsync(stream);

            tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
            await _db.SaveChangesAsync();
        }

        TempData["Success"] = "اطلاعات با موفقیت ثبت گردید.";
        return RedirectToPage("Index");
    }
}
