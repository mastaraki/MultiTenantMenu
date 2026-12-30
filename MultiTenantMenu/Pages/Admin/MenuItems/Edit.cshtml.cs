using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuItems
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
        public EditMenuItemDto Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public int? CategoryId { get; set; }

        // این فیلدها از Tom Select ارسال می‌شوند:
        // شناسه مواد موجود یا متن مواد جدید
        [BindProperty]
        public List<string> SelectedIngredients { get; set; } = new();

        public List<MenuCategory> Categories { get; set; } = new();
        public List<Ingredient> AvailableIngredients { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id, int tenantId, int? categoryId)
        {
            CategoryId = categoryId;
            var entity = await _db.MenuItems
                .IgnoreQueryFilters()
                .Include(m => m.MenuItemIngredients)
                .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId);

            if (entity == null)
                return NotFound();

            Input = new EditMenuItemDto
            {
                Id = entity.Id,
                TenantId = entity.TenantId,
                MenuCategoryId = entity.MenuCategoryId,
                Name = entity.Name,
                Description = entity.Description,
                Price = entity.Price,
                SortOrder = entity.SortOrder,
                IsActive = entity.IsActive,
                CurrentImage = entity.ImagePath,
                IsAvalable = entity.IsAvalable,
                Tag = entity.Tag,
                CalorieCount = entity.CalorieCount,
                EvaporationDurationMinutes = entity.EvaporationDurationMinutes
            };

            SelectedIngredients = entity.MenuItemIngredients
                .Select(x => x.IngredientId.ToString())
                .Distinct()
                .ToList();

            await LoadDataAsync(tenantId);
            return Page();
        }

        public async Task<IActionResult> OnGetItemSuggestionsAsync(int tenantId, string? q, int? excludeId)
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

            var suggestions = await _db.MenuItems
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.IsActive
                    && x.Tenant.IsActive
                    && (!excludeId.HasValue || x.Id != excludeId.Value)
                    && x.Name.Contains(query))
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Tenant.Name)
                .Take(20)
                .Select(x => new
                {
                    id = x.Id,
                    name = x.Name,
                    imagePath = x.ImagePath,
                    tenantId = x.TenantId,
                    tenantName = x.Tenant.Name,
                    categoryName = x.MenuCategory.Title
                })
                .ToListAsync(HttpContext.RequestAborted);

            return new JsonResult(suggestions);
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (ModelState.IsValid && !await _db.MenuCategories
                    .IgnoreQueryFilters()
                    .AnyAsync(x => x.Id == Input.MenuCategoryId && x.TenantId == Input.TenantId))
            {
                ModelState.AddModelError("Input.MenuCategoryId", "دستهٔ انتخاب‌شده برای این تنانت معتبر نیست.");
            }

            // در صورت نامعتبر بودن فرم، لیست‌های لازم برای نمایش دوباره صفحه بارگذاری شوند.
            if (!ModelState.IsValid)
            {
                await LoadDataAsync(Input.TenantId);
                Input.CurrentImage = await _db.MenuItems
                    .IgnoreQueryFilters()
                    .Where(x => x.Id == Input.Id && x.TenantId == Input.TenantId)
                    .Select(x => x.ImagePath)
                    .FirstOrDefaultAsync();
                return Page();
            }

            var entity = await _db.MenuItems
                .IgnoreQueryFilters()
                .Include(m => m.MenuItemIngredients)
                .FirstOrDefaultAsync(m =>
                    m.Id == Input.Id &&
                    m.TenantId == Input.TenantId);

            if (entity == null)
                return NotFound();

            // به‌روزرسانی اطلاعات اصلی
            entity.MenuCategoryId = Input.MenuCategoryId;
            entity.Name = Input.Name;
            entity.Description = Input.Description;
            entity.Price = Input.Price;
            entity.SortOrder = Input.SortOrder;
            entity.IsActive = Input.IsActive;
            entity.IsAvalable = Input.IsAvalable;
            entity.Tag = Input.Tag;
            entity.CalorieCount = Input.CalorieCount;
            entity.EvaporationDurationMinutes = Input.EvaporationDurationMinutes;

            var oldImagePath = entity.ImagePath;
            string? newImagePath = null;

            try
            {
                if (Input.Image is { Length: > 0 })
                {
                    newImagePath = await _imageStorage.SaveWebpAsync(
                        Input.Image,
                        $"uploads/menuitems/{Input.TenantId}",
                        $"uploads/menuitems/{Input.TenantId}",
                        Input.Name,
                        HttpContext.RequestAborted);
                    entity.ImagePath = newImagePath;
                }
                else if (Input.RemoveImage)
                {
                    entity.ImagePath = null;
                }
            }
            catch (InvalidDataException ex)
            {
                _imageStorage.DeleteLocalImage(newImagePath);
                ModelState.AddModelError("Input.Image", ex.Message);
                Input.CurrentImage = oldImagePath;
                await LoadDataAsync(Input.TenantId);
                return Page();
            }
            catch
            {
                _imageStorage.DeleteLocalImage(newImagePath);
                throw;
            }

            var selectedValues = (SelectedIngredients ?? new List<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var finalIngredientIds = new HashSet<int>();

            foreach (var value in selectedValues)
            {
                if (int.TryParse(value, out var ingredientId))
                {
                    // فقط ماده‌ای پذیرفته شود که متعلق به همین Tenant باشد.
                    var belongsToTenant = await _db.Ingredients
                        .IgnoreQueryFilters()
                        .AnyAsync(x =>
                            x.Id == ingredientId &&
                            x.TenantId == Input.TenantId);

                    if (belongsToTenant)
                        finalIngredientIds.Add(ingredientId);

                    continue;
                }

                // مقدار غیرعددی، نام ماده جدید است.
                var name = value.Trim();
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var existingIngredient = await _db.Ingredients
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x =>
                        x.TenantId == Input.TenantId &&
                        x.Name.ToLower() == name.ToLower());

                if (existingIngredient != null)
                {
                    finalIngredientIds.Add(existingIngredient.Id);
                }
                else
                {
                    var newIngredient = new Ingredient
                    {
                        Name = name,
                        TenantId = Input.TenantId,
                        IsActive = true
                    };

                    _db.Ingredients.Add(newIngredient);
                    try
                    {
                        await _db.SaveChangesAsync();
                    }
                    catch
                    {
                        _imageStorage.DeleteLocalImage(newImagePath);
                        throw;
                    }

                    finalIngredientIds.Add(newIngredient.Id);
                }
            }

            // حذف ارتباط‌هایی که از انتخاب کاربر برداشته شده‌اند.
            var linksToRemove = entity.MenuItemIngredients
                .Where(x => !finalIngredientIds.Contains(x.IngredientId))
                .ToList();

            foreach (var link in linksToRemove)
                entity.MenuItemIngredients.Remove(link);

            // افزودن ارتباط‌های جدید، بدون ساخت رکورد تکراری.
            var currentIngredientIds = entity.MenuItemIngredients
                .Select(x => x.IngredientId)
                .ToHashSet();

            foreach (var ingredientId in finalIngredientIds)
            {
                if (currentIngredientIds.Add(ingredientId))
                {
                    entity.MenuItemIngredients.Add(new MenuItemIngredient
                    {
                        MenuItemId = entity.Id,
                        IngredientId = ingredientId
                    });
                }
            }

            try
            {
                await _db.SaveChangesAsync();
            }
            catch
            {
                _imageStorage.DeleteLocalImage(newImagePath);
                throw;
            }

            if (!string.Equals(oldImagePath, entity.ImagePath, StringComparison.OrdinalIgnoreCase))
                _imageStorage.DeleteLocalImage(oldImagePath);

            _menuCache.Invalidate(entity.TenantId.ToString());

            TempData["Success"] = "تغییرات با موفقیت ذخیره شد.";
            return RedirectToPage("Index", new
            {
                tenantId = Input.TenantId,
                categoryId = CategoryId
            });
        }

        private async Task LoadDataAsync(int tenantId)
        {
            Categories = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == tenantId)
                .OrderBy(x => x.Title)
                .ToListAsync();

            AvailableIngredients = await _db.Ingredients
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == tenantId && x.IsActive)
                .OrderBy(x => x.Name)
                .ToListAsync();
        }

    }
}
