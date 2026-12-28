using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.Settings;

public class QRCodeModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly ITenantQrCodeService _qrCodeService;

    public string? QRPath { get; private set; }
    public bool HasQrCode { get; private set; }

    public QRCodeModel(
        AppDbContext db,
        TenantContext tenant,
        ITenantQrCodeService qrCodeService)
    {
        _db = db;
        _tenant = tenant;
        _qrCodeService = qrCodeService;
    }

    public async Task OnGetAsync()
    {
        var tenantId = _tenant.CurrentTenant?.Id;
        if (tenantId == null)
            return;

        HasQrCode = await _db.Tenants
            .Where(t => t.Id == tenantId.Value)
            .Select(t => t.QrCodeImage != null)
            .FirstOrDefaultAsync();

        if (HasQrCode)
            QRPath = Url.Page("/Panel/Settings/QRCode", "Image");
    }

    public async Task<IActionResult> OnGetImageAsync()
    {
        var tenantId = _tenant.CurrentTenant?.Id;
        if (tenantId == null)
            return NotFound();

        var qrImage = await _db.Tenants
            .Where(t => t.Id == tenantId.Value)
            .Select(t => t.QrCodeImage)
            .FirstOrDefaultAsync();

        return qrImage is { Length: > 0 }
            ? File(qrImage, "image/png")
            : NotFound();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var tenantId = _tenant.CurrentTenant?.Id;
        if (tenantId == null)
            return NotFound();

        var tenant = await _db.Tenants.FindAsync(tenantId.Value);
        if (tenant == null)
            return NotFound();

        // تولید دوباره فقط تصویر را عوض می‌کند؛ کلید ثابت Tenant تغییر نمی‌کند.
        tenant.QrCodeImage = _qrCodeService.GeneratePng(tenant);
        await _db.SaveChangesAsync();

        return RedirectToPage();
    }
}
