using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Tenant;
using QRCoder;

namespace MultiTenantMenu.Pages.Panel.Settings;

public class QRCodeModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly IWebHostEnvironment _env;

    public string QRPath { get; set; }

    public QRCodeModel(AppDbContext db, TenantContext tenant, IWebHostEnvironment env)
    {
        _db = db;
        _tenant = tenant;
        _env = env;
    }

    public void OnGet()
    {
        var tanantId = _tenant.CurrentTenant.Id;
        QRPath = $"/qrcodes/tenant_{tanantId}/menu.png";
    }

    public async Task<IActionResult> OnPost()
    {
        var tanant = await _db.Tenants.FindAsync(_tenant.CurrentTenant.Id);

        string menuUrl = tanant.CustomDomain ?? $"https://{tanant.Subdomain}.yourdomain.com";

        var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(menuUrl, QRCodeGenerator.ECCLevel.Q);

        var qrCode = new QRCode(qrCodeData);
        using var bitmap = qrCode.GetGraphic(20);

        var folder = $"/qrcodes/tenant_{tanant.Id}/";
        var serverFolder = Path.Combine(_env.WebRootPath, folder.Trim('/'));

        if (!Directory.Exists(serverFolder))
            Directory.CreateDirectory(serverFolder);

        var savePath = Path.Combine(serverFolder, "menu.png");

        bitmap.Save(savePath);

        return RedirectToPage("QRCode");
    }
}
