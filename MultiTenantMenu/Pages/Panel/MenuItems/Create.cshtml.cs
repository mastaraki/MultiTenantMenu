using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.MenuItems;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly TenantContext _tenant;
    private readonly IWebHostEnvironment _env;
    private readonly IMemoryCache _cache;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;

    public List<MenuCategory> Categories { get; set; }

    public CreateModel(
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

    public async Task OnGet()
    {
        var tanantId = _tenant.CurrentTenant.Id;
        Categories = await _db.MenuCategories.Where(c => c.TenantId == tanantId).ToListAsync();
    }

    public async Task<IActionResult> OnPost(
        string name,
        string description,
        decimal price,
        int categoryId,
        bool isActive,
        int sortOrder,
        IFormFile ImageFile)
    {
        var tanantId = _tenant.CurrentTenant.Id;

        try
        {
            _imageStorage.ValidateMaximumSize(ImageFile);
        }
        catch (InvalidDataException ex)
        {
            Categories = await _db.MenuCategories
                .Where(c => c.TenantId == tanantId)
                .ToListAsync();
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }

        string imagePath = null;

        if (ImageFile != null && ImageFile.Length > 0)
        {
            var folder = $"/uploads/{tanantId}/menu/";
            var serverFolder = Path.Combine(_env.WebRootPath, folder.Trim('/'));

            if (!Directory.Exists(serverFolder))
                Directory.CreateDirectory(serverFolder);

            var filename = Guid.NewGuid() + Path.GetExtension(ImageFile.FileName);
            var savePath = Path.Combine(serverFolder, filename);

            using (var stream = System.IO.File.Create(savePath))
            {
                await ImageFile.CopyToAsync(stream);
            }

            imagePath = folder + filename;
        }

        var item = new MenuItem
        {
            TenantId = tanantId,
            Name = name,
            Description = description,
            Price = price,
            MenuCategoryId = categoryId,
            ImagePath = imagePath,
            IsActive = isActive,
            SortOrder = sortOrder,
        };

        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();
        _menuCache.Invalidate(tanantId.ToString());

        _cache.Remove($"menu_{_tenant.CurrentTenant.Id}");


        return RedirectToPage("Index");
    }
}
