using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuItems;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly IWebHostEnvironment _env;
    private readonly IMemoryCache _cache;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;


    public MenuItem Item { get; set; }
    public List<MenuCategory> Categories { get; set; }

    public EditModel(
        AppDbContext db,
        TenantContext tenant,
        IWebHostEnvironment env,
        IMemoryCache cache,
        TenantMenuCache menuCache,
        MenuImageStorageService imageStorage)
    {
        _db = db;
        _tenant = tenant;
        _env = env;
        _cache = cache;
        _menuCache = menuCache;
        _imageStorage = imageStorage;

    }

    public async Task<IActionResult> OnGet(int id)
    {
        var tenantId = _tenant.CurrentTenant.Id;

        Item = await _db.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId);

        if (Item == null)
            return RedirectToPage("Index");

        Categories = await _db.MenuCategories
            .Where(c => c.TenantId == tenantId)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPost(
        int id,
        string name,
        string description,
        decimal price,
        int categoryId,
        bool isActive,
        int sortOrder,
        IFormFile ImageFile)
    {
        var tenantId = _tenant.CurrentTenant.Id;

        var item = await _db.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId);

        if (item == null)
            return RedirectToPage("Index");

        try
        {
            _imageStorage.ValidateMaximumSize(ImageFile);
        }
        catch (InvalidDataException ex)
        {
            Categories = await _db.MenuCategories
                .Where(c => c.TenantId == tenantId)
                .ToListAsync();
            Item = item;
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        item.Name = name;
        item.Description = description;
        item.Price = price;
        item.MenuCategoryId = categoryId;
        item.IsActive = isActive;
        item.SortOrder = sortOrder;

        // replace image if new one provided
        if (ImageFile != null && ImageFile.Length > 0)
        {
            var folder = $"/uploads/{tenantId}/menu/";
            var serverFolder = Path.Combine(_env.WebRootPath, folder.Trim('/'));

            if (!Directory.Exists(serverFolder))
                Directory.CreateDirectory(serverFolder);

            var filename = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
            var savePath = Path.Combine(serverFolder, filename);

            using (var stream = System.IO.File.Create(savePath))
            {
                await ImageFile.CopyToAsync(stream);
            }

            item.ImagePath = folder + filename;
        }

        await _db.SaveChangesAsync();
        _menuCache.Invalidate(tenantId.ToString());

        _cache.Remove($"menu_{_tenant.CurrentTenant.Id}");


        return RedirectToPage("Index");
    }
}
