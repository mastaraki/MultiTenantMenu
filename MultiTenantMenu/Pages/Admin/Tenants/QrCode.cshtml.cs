using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants
{
    public class QrCodeModel : PageModel
    {
        private readonly AppDbContext _context;
        private readonly ITenantQrCodeService _qrCodeService;

        public QrCodeModel(AppDbContext context, ITenantQrCodeService qrCodeService)
        {
            _context = context;
            _qrCodeService = qrCodeService;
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

            // تولید مجدد فقط تصویر را عوض می‌کند؛ QrPublicKey ثابت می‌ماند.
            tenant.QrCodeImage = _qrCodeService.GeneratePng(tenant);
            await _context.SaveChangesAsync();

            TempData["Success"] = "کد QR پایدار با موفقیت ایجاد یا بروزرسانی شد.";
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
