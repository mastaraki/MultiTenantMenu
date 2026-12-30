using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuCategories
{
    public class EditModel : PageModel
    {
       

        private readonly AppDbContext _db;
        private readonly MenuImageStorageService _imageStorage;
        private readonly TenantMenuCache _menuCache;

        public EditModel(AppDbContext db, MenuImageStorageService imageStorage, TenantMenuCache menuCache)
        {
            _db = db;
            _imageStorage = imageStorage;
            _menuCache = menuCache;          
        }

        [BindProperty]
        public EditMenuCategoryDto EditMenuCategoryDto { get; set; } = new();

        public List<Data.Entities.Tenant> Tenants { get; set; } = new();
        public List<MenuCategory> ParentOptions { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var category = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Include(x => x.Children)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (category == null)
                return NotFound();

            // پر کردن DTO
            EditMenuCategoryDto = new EditMenuCategoryDto
            {
                Id = category.Id,
                TenantId = category.TenantId,
                ParentId = category.ParentId,
                Title = category.Title,
                SortOrder = category.SortOrder,
                IsActive = category.IsActive,
                CurrentImagePath = category.ImagePath   // ✅ این خط

            };

            await LoadPageDataAsync(category);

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

        private async Task LoadPageDataAsync(MenuCategory category)
        {
            Tenants = await _db.Tenants.IgnoreQueryFilters().ToListAsync();

            var all = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == category.TenantId)
                .ToListAsync();

            var blocked = GetBlockedIds(category);

            ParentOptions = all
                .Where(x => !blocked.Contains(x.Id))
                .OrderBy(x => x.Title)
                .ToList();
        }

        private HashSet<int> GetBlockedIds(MenuCategory root)
        {
            var ids = new HashSet<int> { root.Id };

            void Scan(MenuCategory node)
            {
                if (node.Children == null) return;

                foreach (var c in node.Children)
                {
                    ids.Add(c.Id);
                    Scan(c);
                }
            }

            Scan(root);

            return ids;
        }
        public async Task<IActionResult> OnPostAsync()
        {
            // اگر مدل معتبر نیست دوباره اطلاعات صفحه را بارگذاری کن
            if (!ModelState.IsValid)
            {
                var current = await _db.MenuCategories
                    .IgnoreQueryFilters()
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(x => x.Id == EditMenuCategoryDto.Id);

                if (current == null)
                    return NotFound();

                EditMenuCategoryDto.CurrentImagePath = current?.ImagePath;
                await LoadPageDataAsync(current);
                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";

                return Page();
            }

            // پیدا کردن رکورد
            var entity = await _db.MenuCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == EditMenuCategoryDto.Id);

            if (entity == null)
                return NotFound();

            var oldImagePath = entity.ImagePath;
            string? newImagePath = null;

            try
            {
                if (EditMenuCategoryDto.Image is { Length: > 0 })
                {
                    newImagePath = await _imageStorage.SaveWebpAsync(
                        EditMenuCategoryDto.Image,
                        $"uploads/menucategories/{entity.TenantId}",
                        $"uploads/menucategories/{entity.TenantId}",
                        EditMenuCategoryDto.Title,
                        HttpContext.RequestAborted);
                    entity.ImagePath = newImagePath;
                }
                else if (EditMenuCategoryDto.RemoveImage)
                {
                    entity.ImagePath = null;
                }

                // بروزرسانی سایر فیلدها
                entity.Title = EditMenuCategoryDto.Title?.Trim();
                entity.ParentId = EditMenuCategoryDto.ParentId;
                entity.SortOrder = EditMenuCategoryDto.SortOrder;
                entity.IsActive = EditMenuCategoryDto.IsActive;

                await _db.SaveChangesAsync();
            }
            catch (InvalidDataException ex)
            {
                _imageStorage.DeleteLocalImage(newImagePath);
                ModelState.AddModelError("EditMenuCategoryDto.Image", ex.Message);
                EditMenuCategoryDto.CurrentImagePath = oldImagePath;
                await LoadPageDataAsync(entity);
                return Page();
            }
            catch
            {
                _imageStorage.DeleteLocalImage(newImagePath);
                throw;
            }

            if (!string.Equals(oldImagePath, entity.ImagePath, StringComparison.OrdinalIgnoreCase))
                _imageStorage.DeleteLocalImage(oldImagePath);

            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
            _menuCache.Invalidate(entity.TenantId.ToString());

            TempData["Success"] = "عملیات با موفقیت انجام شد.";

            return RedirectToPage("Index", new { tenantId = entity.TenantId });
        }

        
    }
}
