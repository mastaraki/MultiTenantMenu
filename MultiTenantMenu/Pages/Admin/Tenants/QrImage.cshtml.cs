using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;

namespace MultiTenantMenu.Pages.Admin.Tenants
{
    public class QrImageModel : PageModel
    {
        private readonly AppDbContext _context;

        public QrImageModel(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult OnGet(int tenentId)
        {
            var tenant = _context.Tenants.Find(tenentId);

            if (tenant == null || tenant.QrCodeImage == null)
                return NotFound();

            return File(tenant.QrCodeImage, "image/png");
        }
    }
}
