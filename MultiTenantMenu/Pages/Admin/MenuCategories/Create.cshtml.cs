using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.MenuCategories
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public CreateModel(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [BindProperty]
        public CreateMenuCategoryDto CreateMenuCategoryDto { get; set; } = new();

        public List<MenuCategory> ParentOptions { get; set; } = new();


        public async Task<IActionResult> OnGetAsync(int tenantId)
        {
            CreateMenuCategoryDto = new CreateMenuCategoryDto { TenantId = tenantId };
            return Page();
        }

       

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
                return Page();

            }

            string? imagePath = null;

            if (CreateMenuCategoryDto.Image != null)
            {
                string folder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "menucategories",
                    CreateMenuCategoryDto.TenantId.ToString()
                );

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid() + Path.GetExtension(CreateMenuCategoryDto.Image.FileName);

                string filePath = Path.Combine(folder, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await CreateMenuCategoryDto.Image.CopyToAsync(stream);

                imagePath = $"/uploads/menucategories/{CreateMenuCategoryDto.TenantId}/{fileName}";
            }

            var category = new MenuCategory
            {
                TenantId = CreateMenuCategoryDto.TenantId,
                ParentId = CreateMenuCategoryDto.ParentId,
                Title = CreateMenuCategoryDto.Title?.Trim(),
                SortOrder = CreateMenuCategoryDto.SortOrder,
                IsActive = CreateMenuCategoryDto.IsActive,
                ImagePath = imagePath
            };

            _db.MenuCategories.Add(category);
            await _db.SaveChangesAsync();
            TempData["Success"] = "عملیات با موفقیت امجام شد.";


            return RedirectToPage("Index", new { tenantId = category.TenantId });
        }
    }

    //public class CreateModel : PageModel
    //{
    //    private readonly AppDbContext _db;
    //    public CreateModel(AppDbContext db) => _db = db;

    //    [BindProperty]
    //    public CreateMenuCategoryDto CreateMenuCategoryDto { get; set; } = new();

    //    public List<Data.Entities.Tenant> Tenants { get; set; } = new();
    //    public List<MenuCategory> ParentOptions { get; set; } = new();

    //    public async Task<IActionResult> OnGetAsync(int tenantId)
    //    {
    //        // لیست تننت ها
    //       // Tenants = await _db.Tenants.IgnoreQueryFilters().Where(x => x.Id == tenantId).ToListAsync();

    //        // ParentOptions فعلاً خالی چون Tenant بعداً انتخاب می‌شود
    //        ParentOptions = await _db.MenuCategories
    //                .IgnoreQueryFilters()
    //                .Where(x => x.TenantId == tenantId)
    //                .OrderBy(x => x.Title)
    //                .ToListAsync();

    //        CreateMenuCategoryDto.TenantId = tenantId;

    //        return Page();
    //    }

    //    public async Task<IActionResult> OnPostAsync()
    //    {

    //        if (!ModelState.IsValid)
    //            return Page();

    //        var category = new MenuCategory
    //        {
    //            TenantId = CreateMenuCategoryDto.TenantId,
    //            ParentId = CreateMenuCategoryDto.ParentId,
    //            Title = CreateMenuCategoryDto.Title?.Trim(),
    //            SortOrder = CreateMenuCategoryDto.SortOrder,
    //            IsActive = CreateMenuCategoryDto.IsActive
    //        };

    //        _db.MenuCategories.Add(category);
    //        await _db.SaveChangesAsync();

    //        return RedirectToPage("Index", new { tenantId = category.TenantId });
    //    }

    //}
}