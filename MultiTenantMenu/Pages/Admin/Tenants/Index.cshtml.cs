using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Helpers;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ITenantUrlBuilder _urlBuilder;

    public IndexModel(AppDbContext db, ITenantUrlBuilder urlBuilder)
    {
        _db = db;
        _urlBuilder = urlBuilder;
    }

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
                Subdomain = t.Subdomain ?? string.Empty,
                Slug = t.Slug,
                CustomDomain = t.CustomDomain,
                Theme = t.Theme.Name,
                IsActive = t.IsActive,
                ImagePath = t.ImagePath, // <--- اضافه کردن این خط (مطمئن شوید در TenantDto وجود دارد)

                HasQrCode = t.QrCodeImage != null
            });

        // از PageIndex کلاس استفاده می‌کنیم
        TenantDto = await PaginatedList<TenantDto>.CreateAsync(query, PageIndex, pageSize);

        foreach (var tenant in TenantDto)
        {
            if (string.IsNullOrWhiteSpace(tenant.CustomDomain) &&
                string.IsNullOrWhiteSpace(tenant.Subdomain) &&
                string.IsNullOrWhiteSpace(tenant.Slug))
            {
                continue;
            }

            tenant.MenuUrl = _urlBuilder.BuildMenuUrl(new Data.Entities.Tenant
            {
                Id = tenant.Id,
                Name = tenant.Name,
                Slug = tenant.Slug,
                Subdomain = tenant.Subdomain,
                CustomDomain = tenant.CustomDomain
            });
        }
    }

}
