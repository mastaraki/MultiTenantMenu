using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using QRCoder;

namespace MultiTenantMenu.Pages.Admin.Tenants
{
    public class QrCodeModel : PageModel
    {
        private readonly AppDbContext _context;
        private readonly ITenantUrlBuilder _urlBuilder;

        public QrCodeModel(AppDbContext context, ITenantUrlBuilder urlBuilder)
        {
            _context = context;
            _urlBuilder = urlBuilder;
        }

        // ۱. مشاهده تصویر QR (به عنوان عکس)
        // آدرس: /Admin/Tenants/QrCode?handler=Image&tenantId=1
        public async Task<IActionResult> OnGetImageAsync(int tenantId)
        {
            var tenant = await _context.Tenants.FindAsync(tenantId);

            if (tenant == null || tenant.QrCodeImage == null || tenant.QrCodeImage.Length == 0)
                return NotFound();

            return File(tenant.QrCodeImage, "image/png");
        }

        // ۲. ساخت کد QR
        // آدرس: /Admin/Tenants/QrCode?handler=Generate&tenantId=1
        public async Task<IActionResult> OnGetGenerateAsync(int tenantId)
        {
            var tenant = await _context.Tenants.FindAsync(tenantId);
            if (tenant == null)
                return NotFound();

            if (tenant.QrCodeImage != null)
            {
                TempData["Error"] = "کد کیوآر قبلاً ایجاد شده است.";
                return RedirectToPage("/Admin/Tenants/Index");
            }

            var menuUrl = _urlBuilder.BuildMenuUrl(tenant);

            using var qrGenerator = new QRCodeGenerator();
            using var qrData = qrGenerator.CreateQrCode(menuUrl, QRCodeGenerator.ECCLevel.Q);
            var qrCode = new PngByteQRCode(qrData);

            tenant.QrCodeImage = qrCode.GetGraphic(10);
            await _context.SaveChangesAsync();

            TempData["Success"] = "کد QR با موفقیت ایجاد شد.";
            return RedirectToPage("/Admin/Tenants/Index");
        }

        // ۳. حذف کد QR
        // آدرس: /Admin/Tenants/QrCode?handler=Delete&tenantId=1
        public async Task<IActionResult> OnGetDeleteAsync(int tenantId)
        {
            var tenant = await _context.Tenants.FindAsync(tenantId);
            if (tenant == null)
                return NotFound();

            tenant.QrCodeImage = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = "کد QR با موفقیت حذف شد.";
            return RedirectToPage("/Admin/Tenants/Index");
        }
    }
}
