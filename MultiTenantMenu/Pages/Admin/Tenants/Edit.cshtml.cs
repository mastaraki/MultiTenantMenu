using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public EditModel(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    [BindProperty]
    public TenantEditDto TenantDto { get; set; } = new();
    public SelectList ThemeList { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (tenant == null) 
        {
            TempData["Error"] = "اطلاعات یافت نشد";
            return Page();
        }

        TenantDto = MapToDto(tenant);
        ThemeList = new SelectList(await _db.Themes.Where(t => t.IsActive).ToListAsync(), "Id", "Name");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        //ThemeList = ThemeConstants.All; // مقداردهی مجدد لیست تم‌ها برای نمایش در صورت بروز خطا

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var tenant = await _db.Tenants.FirstOrDefaultAsync(x => x.Id == TenantDto.Id);

        if (tenant == null)
        {
            TempData["Error"] = "اطلاعات یافت نشد";
            return Page();
        }

        // منطق آپلود عکس جدید با ساختار مشابه Create
        if (TenantDto.Image != null && TenantDto.Image.Length > 0)
        {
            // 1. تعیین مسیر پوشه اختصاصی: wwwroot/uploads/tenants/{tenantId}
            string folder = Path.Combine(
                _env.WebRootPath,
                "uploads",
                "tenants",
                tenant.Id.ToString()
            );

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            // 2. حذف عکس قدیمی (اگر وجود دارد)
            if (!string.IsNullOrEmpty(tenant.ImagePath))
            {
                var oldPath = Path.Combine(_env.WebRootPath, tenant.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(oldPath))
                    System.IO.File.Delete(oldPath);
            }

            // 3. ذخیره فایل جدید
            string fileName = Guid.NewGuid() + Path.GetExtension(TenantDto.Image.FileName);
            string filePath = Path.Combine(folder, fileName);

            using var stream = new FileStream(filePath, FileMode.Create);
            await TenantDto.Image.CopyToAsync(stream);

            // 4. به‌روزرسانی مسیر در دیتابیس
            tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
        }

        UpdateEntity(tenant);
        await _db.SaveChangesAsync();

        TempData["Success"] = "تغییرات با موفقیت ذخیره شد.";
        return RedirectToPage("./Index");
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
            //Theme = tenant.Theme,
            ThemeId = tenant.ThemeId,
            IsActive = tenant.IsActive,
            WorkingTimesJson = tenant.WorkingTimesJson,
            CurrentImage = tenant.ImagePath // انتقال مسیر عکس به DTO برای نمایش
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
       // tenant.Theme = TenantDto.Theme;
       tenant.ThemeId = TenantDto.ThemeId;
        tenant.IsActive = TenantDto.IsActive;
        // توجه: فیلد LogoPath در متد OnPost مستقیماً آپدیت شد
    }
}
