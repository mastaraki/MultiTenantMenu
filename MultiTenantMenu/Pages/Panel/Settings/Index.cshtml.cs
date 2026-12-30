using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.Settings;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly IWebHostEnvironment _env;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;

    public MultiTenantMenu.Data.Entities.Tenant Tenant { get; set; }

    public IndexModel(
        AppDbContext db,
        TenantContext tenant,
        IWebHostEnvironment env,
        TenantMenuCache menuCache,
        MenuImageStorageService imageStorage)
    {
        _db = db;
        _tenant = tenant;
        _env = env;
        _menuCache = menuCache;
        _imageStorage = imageStorage;
    }

    public void OnGet()
    {
        Tenant = _tenant.CurrentTenant;
    }

    public async Task<IActionResult> OnPost(
        string name,
        string phone,
        string address,
        string shortDescription,
        string themeColor,
        string defaultLanguage,
        IFormFile Logo)
    {
        var tanant = await _db.Tenants.FindAsync(_tenant.CurrentTenant.Id);
        if (tanant == null)
            return NotFound();

        try
        {
            _imageStorage.ValidateMaximumSize(Logo);
        }
        catch (InvalidDataException ex)
        {
            Tenant = tanant;
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        tanant.Name = name;
        tanant.Phone = phone;
        tanant.Address = address;
        tanant.Description = shortDescription;
        tanant.DefaultLanguage = defaultLanguage;

        // لوگو
        if (Logo != null && Logo.Length > 0)
        {
            var folder = $"/uploads/{tanant.Id}/logo/";
            var serverFolder = Path.Combine(_env.WebRootPath, folder.Trim('/'));
            if (!Directory.Exists(serverFolder))
                Directory.CreateDirectory(serverFolder);

            var filename = Guid.NewGuid() + Path.GetExtension(Logo.FileName);
            var savePath = Path.Combine(serverFolder, filename);

            using (var stream = System.IO.File.Create(savePath))
            {
                await Logo.CopyToAsync(stream);
            }

            tanant.ImagePath = folder + filename;
        }

        await _db.SaveChangesAsync();
        _menuCache.Invalidate(tanant.Id.ToString());

        return RedirectToPage("Index");
    }
}
