using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db) => _db = db;

    public PaginatedList<TenantDto> TenantDto { get; set; }

    // فقط از این ویژگی استفاده می‌کنیم. Name = "p" باعث می‌شود URL به شکل ?p=2 باشد
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageIndex { get; set; } = 1;

    public async Task OnGetAsync()
    {
        // اگر کاربر عددی کمتر از 1 وارد کرد، آن را اصلاح کن
        if (PageIndex < 1) PageIndex = 1;

        int pageSize = 10;

        var query = _db.Tenants
            .AsNoTracking()
            .OrderByDescending(t => t.Id)
            .Select(t => new TenantDto
            {
                Id = t.Id,
                Name = t.Name,
                Subdomain = t.Subdomain,
                Theme = t.Theme.Name,
                IsActive = t.IsActive,
                ImagePath = t.ImagePath, // <--- اضافه کردن این خط (مطمئن شوید در TenantDto وجود دارد)

                HasQrCode = t.QrCodeImage != null
            });

        // از PageIndex کلاس استفاده می‌کنیم
        TenantDto = await PaginatedList<TenantDto>.CreateAsync(query, PageIndex, pageSize);
    }



}
