using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuCategories
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly TenantMenuCache _menuCache;

        public CreateModel(AppDbContext db, IWebHostEnvironment env, TenantMenuCache menuCache)
        {
            _db = db;
            _env = env;
            _menuCache = menuCache;
        }

        [BindProperty]
        public CreateMenuCategoryDto CreateMenuCategoryDto { get; set; } = new();

        public List<MenuCategory> ParentOptions { get; set; } = new();


        public async Task<IActionResult> OnGetAsync(int tenantId)
        {
            CreateMenuCategoryDto = new CreateMenuCategoryDto { TenantId = tenantId };
            await LoadParentOptionsAsync(tenantId);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (CreateMenuCategoryDto.ParentId is int parentId &&
                !await _db.MenuCategories.IgnoreQueryFilters().AnyAsync(x =>
                    x.Id == parentId && x.TenantId == CreateMenuCategoryDto.TenantId))
            {
                ModelState.AddModelError("CreateMenuCategoryDto.ParentId", "دستهٔ والد معتبر نیست.");
            }

            if (!ModelState.IsValid)
            {
                await LoadParentOptionsAsync(CreateMenuCategoryDto.TenantId);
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

            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
            _menuCache.Invalidate(category.TenantId.ToString());

            TempData["Success"] = "عملیات با موفقیت انجام شد.";


            return RedirectToPage("Index", new { tenantId = category.TenantId });
        }

        private async Task LoadParentOptionsAsync(int tenantId)
        {
            ParentOptions = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == tenantId)
                .OrderBy(x => x.ParentId)
                .ThenBy(x => x.SortOrder)
                .ToListAsync();
        }
    }

}
