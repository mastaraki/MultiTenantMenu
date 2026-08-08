using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using QRCoder;
namespace MultiTenantMenu.Pages.Admin.Tenants
{ 
public class GenerateQrModel : PageModel
{
    private readonly AppDbContext _context;
    private readonly ITenantUrlBuilder _urlBuilder;

    public GenerateQrModel(AppDbContext context, ITenantUrlBuilder urlBuilder)
    {
        _context = context;
        _urlBuilder = urlBuilder;

    }

    public async Task<IActionResult> OnGetAsync(int tenantId)
{
    var tenant = await _context.Tenants.FindAsync(tenantId);
    if (tenant == null)
        return NotFound();

    // اگر QR وجود دارد، دوباره نساز
    if (tenant.QrCodeImage != null)
            {
                TempData["Error"] = "کد کیوآر وجود دارد.";
                            return RedirectToPage("/Admin/Tenants/Index");

            }

    var menuUrl = _urlBuilder.BuildMenuUrl(tenant);

    using var qrGenerator = new QRCodeGenerator();
    using var qrData = qrGenerator.CreateQrCode(menuUrl, QRCodeGenerator.ECCLevel.Q);
    var qrCode = new PngByteQRCode(qrData);

    tenant.QrCodeImage = qrCode.GetGraphic(10);

    await _context.SaveChangesAsync();

            TempData["Success"] = "رستوران با موفقیت ایجاد شد";

            return RedirectToPage("/Admin/Tenants/Index");
}
}
}