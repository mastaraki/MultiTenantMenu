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
        private readonly MenuImageStorageService _imageStorage;
        private readonly TenantMenuCache _menuCache;

        public CreateModel(AppDbContext db, MenuImageStorageService imageStorage, TenantMenuCache menuCache)
        {
            _db = db;
            _imageStorage = imageStorage;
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

        public async Task<IActionResult> OnGetCategorySuggestionsAsync(int tenantId, string? q, int? excludeId)
        {
            var query = q?.Trim();
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
                return new JsonResult(Array.Empty<object>());

            var targetTenantExists = await _db.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x => x.Id == tenantId && x.IsActive, HttpContext.RequestAborted);

            if (!targetTenantExists)
                return NotFound();

            var suggestions = await _db.MenuCategories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.IsActive
                    && x.Tenant.IsActive
                    && (!excludeId.HasValue || x.Id != excludeId.Value)
                    && x.Title.Contains(query))
                .OrderBy(x => x.Title)
                .ThenBy(x => x.Tenant.Name)
                .Take(20)
                .Select(x => new
                {
                    id = x.Id,
                    name = x.Title,
                    imagePath = x.ImagePath,
                    tenantId = x.TenantId,
                    tenantName = x.Tenant.Name,
                    categoryName = x.Parent == null ? "ریشه" : x.Parent.Title
                })
                .ToListAsync(HttpContext.RequestAborted);

            return new JsonResult(suggestions);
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

            try
            {
                if (CreateMenuCategoryDto.Image is { Length: > 0 })
                {
                    imagePath = await _imageStorage.SaveWebpAsync(
                        CreateMenuCategoryDto.Image,
                        $"uploads/menucategories/{CreateMenuCategoryDto.TenantId}",
                        $"uploads/menucategories/{CreateMenuCategoryDto.TenantId}",
                        CreateMenuCategoryDto.Title,
                        HttpContext.RequestAborted);
                }
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError("CreateMenuCategoryDto.Image", ex.Message);
                await LoadParentOptionsAsync(CreateMenuCategoryDto.TenantId);
                return Page();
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

            try
            {
                _db.MenuCategories.Add(category);
                await _db.SaveChangesAsync();
            }
            catch
            {
                _imageStorage.DeleteLocalImage(imagePath);
                throw;
            }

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
