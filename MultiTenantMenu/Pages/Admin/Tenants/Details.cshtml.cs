using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class DetailsModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly ITenantUrlBuilder _urlBuilder;

    public DetailsModel(AppDbContext context, ITenantUrlBuilder urlBuilder)
    {
        _context = context;
        _urlBuilder = urlBuilder;
    }

    public TenantDetailsDto Tenant { get; set; } = new();
    public string MenuUrl { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id)
    {
    
        var tenantEntity = await _context.Tenants
            .AsNoTracking()
            .Include(t => t.Theme)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tenantEntity == null)
        {
            TempData["Error"] = "اطلاعات یافت نشد.";
            return RedirectToPage("./Index");
        }

        Tenant = new TenantDetailsDto
        {
            Id = tenantEntity.Id,
            Name = tenantEntity.Name,
            Slug = tenantEntity.Slug,
            CustomDomain = tenantEntity.CustomDomain,
            Subdomain = tenantEntity.Subdomain,
            Theme = tenantEntity.Theme?.Name,
            Phone = tenantEntity.Phone,
            Address = tenantEntity.Address,
            Description = tenantEntity.Description,
            QrCodeImage = tenantEntity.QrCodeImage,
            IsActive = tenantEntity.IsActive,
            ImagePath = tenantEntity.ImagePath
        };

        MenuUrl = _urlBuilder.BuildMenuUrl(tenantEntity);

        return Page();
    }




    public IActionResult OnGetDownloadQr(int tenentId)
    {
        var tenant = _context.Tenants.Find(tenentId);
        if (tenant == null || tenant.QrCodeImage == null)
        {
            TempData["Error"] = "اطلاعات یافت نشد.";

            return Page();
        }
        string fileName = $"{tenant.Slug}_qr.png";
        return File(tenant.QrCodeImage, "image/png", fileName);
    }
}
