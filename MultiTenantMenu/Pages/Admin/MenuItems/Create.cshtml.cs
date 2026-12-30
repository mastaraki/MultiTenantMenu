using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuItems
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
        public CreateMenuItemDto Input { get; set; } = new();

        // دریافت مقادیر انتخاب‌شده (شامل آی‌دی‌های موجود یا متن‌های جدید تایپ‌شده)
        [BindProperty]
        public List<string> SelectedIngredients { get; set; } = new();

        public List<MenuCategory> Categories { get; set; } = new();

        public List<SelectListItem> CategoryOptions { get; set; } = new();

        public List<Ingredient> AvailableIngredients { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int tenantId, int? categoryId)
        {
            await LoadData(tenantId);

            if (categoryId.HasValue)
            {
                if (!Categories.Any(x => x.Id == categoryId.Value))
                    return NotFound();

                Input.MenuCategoryId = categoryId.Value;
            }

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

        private async Task LoadData(int tenantId)
        {
            Categories = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(c => c.TenantId == tenantId)
                .ToListAsync();

            var categoriesById = Categories.ToDictionary(x => x.Id);
            CategoryOptions = Categories.Select(category =>
            {
                var parts = new Stack<string>();
                MenuCategory? current = category;
                var seen = new HashSet<int>();
                while (current != null && seen.Add(current.Id))
                {
                    parts.Push(current.Title.Trim());
                    current = current.ParentId.HasValue && categoriesById.TryGetValue(current.ParentId.Value, out var parent)
                        ? parent
                        : null;
                }

                return new SelectListItem(string.Join(" > ", parts), category.Id.ToString());
            }).OrderBy(option => option.Text, StringComparer.CurrentCulture).ToList();

            AvailableIngredients = await _db.Ingredients
                .IgnoreQueryFilters()
                .Where(i => i.TenantId == tenantId && i.IsActive)
                .OrderBy(i => i.Name)
                .ToListAsync();

            Input.TenantId = tenantId;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var validCategory = Input.MenuCategoryId > 0 && await _db.MenuCategories
                .IgnoreQueryFilters()
                .AnyAsync(x => x.Id == Input.MenuCategoryId && x.TenantId == Input.TenantId);

            if (!validCategory)
                ModelState.AddModelError("Input.MenuCategoryId", "دستهٔ انتخاب‌شده برای این تنانت معتبر نیست.");

            if (!ModelState.IsValid)
            {
                await LoadData(Input.TenantId);
                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
                return Page();
            }

            string? imagePath = null;

            try
            {
                if (Input.Image is { Length: > 0 })
                {
                    imagePath = await _imageStorage.SaveWebpAsync(
                        Input.Image,
                        $"uploads/menuitems/{Input.TenantId}",
                        $"uploads/menuitems/{Input.TenantId}",
                        Input.Name,
                        HttpContext.RequestAborted);
                }
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError("Input.Image", ex.Message);
                await LoadData(Input.TenantId);
                return Page();
            }

            var entity = new MenuItem
            {
                TenantId = Input.TenantId,
                MenuCategoryId = Input.MenuCategoryId,
                Name = Input.Name,
                Description = Input.Description,
                Price = Input.Price,
                SortOrder = Input.SortOrder,
                IsActive = Input.IsActive,
                ImagePath = imagePath,
                IsAvalable = Input.IsAvalable,
                Tag = Input.Tag,
                CalorieCount = Input.CalorieCount,
                EvaporationDurationMinutes = Input.EvaporationDurationMinutes
                
            };

            // پردازش مواد تشکیل‌دهنده و تضمین عدم تکرار کلیدها (جلوگیری از Identity Conflict)
            if (SelectedIngredients != null && SelectedIngredients.Any())
            {
                // ۱. پاکسازی موارد خالی و یکتا کردن مقادیر ارسال‌شده
                var uniqueInputs = SelectedIngredients
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .SelectMany(s => s.Split(new[] { ',', '،', ';', '؛', '\n', '\r' },
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var finalIngredientIds = new HashSet<int>();

                foreach (var rawValue in uniqueInputs)
                {
                    // اگر ورودی عدد بود (شناسه آیتم موجود)
                    var isNewIngredientName = rawValue.StartsWith("new-ingredient:", StringComparison.Ordinal);
                    if (!isNewIngredientName && int.TryParse(rawValue, out int existingId))
                    {
                        var belongsToTenant = await _db.Ingredients
                            .IgnoreQueryFilters()
                            .AnyAsync(x => x.Id == existingId && x.TenantId == Input.TenantId);

                        if (belongsToTenant)
                            finalIngredientIds.Add(existingId);
                    }
                    else
                    {
                        // اگر متن بود، چک می‌کنیم در این تننت از قبل هست یا نه
                        var cleanName = isNewIngredientName ? rawValue["new-ingredient:".Length..].Trim() : rawValue.Trim();
                        if (cleanName.Length == 0) continue;
                        var existingIng = await _db.Ingredients
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.TenantId == Input.TenantId && x.Name.ToLower() == cleanName.ToLower());

                        if (existingIng != null)
                        {
                            finalIngredientIds.Add(existingIng.Id);
                        }
                        else
                        {
                            var newIngredient = new Ingredient
                            {
                                Name = cleanName,
                                TenantId = Input.TenantId,
                                IsActive = true
                            };

                            _db.Ingredients.Add(newIngredient);
                            await _db.SaveChangesAsync(); // تولید شناسه جدید

                            finalIngredientIds.Add(newIngredient.Id);
                        }
                    }
                }

                // ۲. افزودن شناسه‌های کاملاً یکتا به جدول واسط
                foreach (var ingId in finalIngredientIds)
                {
                    entity.MenuItemIngredients.Add(new MenuItemIngredient
                    {
                        IngredientId = ingId
                    });
                }
            }

            try
            {
                _db.MenuItems.Add(entity);
                await _db.SaveChangesAsync();
            }
            catch
            {
                _imageStorage.DeleteLocalImage(imagePath);
                throw;
            }

            _menuCache.Invalidate(entity.TenantId.ToString());


            TempData["Success"] = "عملیات با موفقیت انجام شد.";
            return RedirectToPage("Index", new
            {
                tenantId = Input.TenantId,
                categoryId = entity.MenuCategoryId
            });
        }
    }
}
