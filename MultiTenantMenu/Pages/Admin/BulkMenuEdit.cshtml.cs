using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin;

[RequestFormLimits(ValueCountLimit = 80000, MultipartBodyLengthLimit = 12 * 1024 * 1024)]
public sealed class BulkMenuEditModel : PageModel
{
    private const int MaxItemRows = 5000;
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;

    public BulkMenuEditModel(
        AppDbContext db,
        IWebHostEnvironment environment,
        TenantMenuCache menuCache,
        MenuImageStorageService imageStorage)
    {
        _db = db;
        _environment = environment;
        _menuCache = menuCache;
        _imageStorage = imageStorage;
    }

    [BindProperty]
    public EditInput Input { get; set; } = new();

    public int TenantId { get; private set; }
    public string TenantName { get; private set; } = string.Empty;
    public List<CategoryOption> Categories { get; private set; } = new();
    public List<string> IngredientNames { get; private set; } = new();
    public List<string> Errors { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int tenantId, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId, cancellationToken)) return NotFound();

        var items = await _db.MenuItems.IgnoreQueryFilters().AsNoTracking()
            .Include(x => x.MenuItemIngredients).ThenInclude(x => x.Ingredient)
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.MenuCategory.SortOrder).ThenBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Take(MaxItemRows + 1)
            .ToListAsync(cancellationToken);

        if (items.Count > MaxItemRows)
            Errors.Add($"این tenant بیش از {MaxItemRows} آیتم دارد؛ ویرایش گروهی در هر نوبت تا {MaxItemRows} آیتم را نمایش می‌دهد.");

        Input.Items = items.Take(MaxItemRows).Select(item => new EditItemRow
        {
            Id = item.Id,
            CategoryId = item.MenuCategoryId,
            Name = item.Name,
            Price = item.Price.ToString(CultureInfo.InvariantCulture),
            Description = item.Description,
            SortOrder = item.SortOrder.ToString(CultureInfo.InvariantCulture),
            ImagePath = item.ImagePath,
            Tag = item.Tag,
            CalorieCount = item.CalorieCount,
            EvaporationDurationMinutes = item.EvaporationDurationMinutes?.ToString(CultureInfo.InvariantCulture),
            IsAvailable = item.IsAvalable ? "true" : "false",
            IsActive = item.IsActive ? "true" : "false",
            Ingredients = string.Join("، ", item.MenuItemIngredients
                .Where(link => link.Ingredient.TenantId == tenantId)
                .Select(link => link.Ingredient.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase))
        }).ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int tenantId, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId, cancellationToken)) return NotFound();
        Input ??= new EditInput();
        Input.Items ??= new List<EditItemRow>();

        if (Input.Items.Count == 0) Errors.Add("آیتمی برای ذخیره ارسال نشده است.");
        if (Input.Items.Count > MaxItemRows) Errors.Add($"حداکثر {MaxItemRows} آیتم را در هر نوبت ویرایش کن.");

        var categoryIds = Categories.Select(x => x.Id).ToHashSet();
        var seenIds = new HashSet<int>();
        var plans = new List<EditItemPlan>();
        for (var i = 0; i < Input.Items.Count; i++)
        {
            var row = Input.Items[i];
            if (row.Id <= 0 || !seenIds.Add(row.Id))
            {
                Errors.Add($"ردیف {i + 1}: شناسهٔ آیتم معتبر نیست یا تکراری است.");
                continue;
            }

            var name = Clean(row.Name);
            if (name.Length == 0 || name.Length > 200)
            {
                Errors.Add($"ردیف {i + 1}: عنوان آیتم باید بین ۱ تا ۲۰۰ نویسه باشد.");
                continue;
            }
            if (!categoryIds.Contains(row.CategoryId))
            {
                Errors.Add($"آیتم «{name}»: دستهٔ انتخاب‌شده متعلق به این tenant نیست.");
                continue;
            }

            var price = ParsePrice(row.Price);
            if (!price.HasValue || price.Value < 0)
            {
                Errors.Add($"آیتم «{name}»: قیمت باید عدد صفر یا بزرگ‌تر باشد.");
                continue;
            }
            var sortOrder = ParseNonNegativeInt(row.SortOrder, i, "ترتیب نمایش");
            var duration = ParseNullableInt(row.EvaporationDurationMinutes, i, "زمان آماده‌سازی");
            if (sortOrder == null || (row.EvaporationDurationMinutes?.Trim().Length > 0 && duration == null)) continue;
            if (duration < 0)
            {
                Errors.Add($"آیتم «{name}»: زمان آماده‌سازی نمی‌تواند منفی باشد.");
                continue;
            }

            if (row.Description?.Length > 2000 || row.ImagePath?.Length > 500 || row.Tag?.Length > 100 || row.CalorieCount?.Length > 50)
            {
                Errors.Add($"آیتم «{name}»: طول توضیحات، مسیر تصویر، تگ یا کالری از حد مجاز بیشتر است.");
                continue;
            }
            if (!ValidateImagePath(row.ImagePath))
            {
                Errors.Add($"آیتم «{name}»: مسیر تصویر معتبر نیست.");
                continue;
            }

            var ingredients = ParseIngredientNames(row.Ingredients);
            if (ingredients.Any(x => x.Length > 100))
            {
                Errors.Add($"آیتم «{name}»: نام هر مادهٔ تشکیل‌دهنده حداکثر ۱۰۰ نویسه است.");
                continue;
            }
            if (!TryParseBoolean(row.IsAvailable, out var isAvailable) || !TryParseBoolean(row.IsActive, out var isActive))
            {
                Errors.Add($"آیتم «{name}»: وضعیت موجود و فعال معتبر نیست.");
                continue;
            }

            plans.Add(new EditItemPlan(row.Id, row.CategoryId, name, price.Value, CleanOptional(row.Description), sortOrder.Value,
                CleanOptional(row.ImagePath), CleanOptional(row.Tag), CleanOptional(row.CalorieCount), duration,
                isAvailable, isActive, ingredients));
        }

        if (Errors.Count > 0) return Page();

        var trackedItems = new List<MenuItem>();
        foreach (var idChunk in plans.Select(x => x.Id).Chunk(1000))
        {
            var ids = idChunk.ToArray();
            trackedItems.AddRange(await _db.MenuItems.IgnoreQueryFilters()
                .Include(x => x.MenuItemIngredients).ThenInclude(x => x.Ingredient)
                .Where(x => x.TenantId == tenantId && ids.Contains(x.Id))
                .ToListAsync(cancellationToken));
        }
        if (trackedItems.Count != plans.Count)
        {
            Errors.Add("یک یا چند آیتم دیگر وجود ندارد یا متعلق به این tenant نیست. صفحه را تازه‌سازی و دوباره ویرایش کن.");
            return Page();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var itemById = trackedItems.ToDictionary(x => x.Id);
            var ingredientByName = (await _db.Ingredients.IgnoreQueryFilters()
                    .Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
                .GroupBy(x => NormalizeIngredientName(x.Name), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

            var newIngredients = new List<Ingredient>();
            foreach (var name in plans.SelectMany(x => x.IngredientNames).DistinctBy(NormalizeIngredientName, StringComparer.OrdinalIgnoreCase))
            {
                var key = NormalizeIngredientName(name);
                if (ingredientByName.ContainsKey(key)) continue;
                var ingredient = new Ingredient { TenantId = tenantId, Name = name, IsActive = true };
                newIngredients.Add(ingredient);
                ingredientByName[key] = ingredient;
            }
            if (newIngredients.Count > 0)
            {
                _db.Ingredients.AddRange(newIngredients);
                await _db.SaveChangesAsync(cancellationToken);
            }

            foreach (var plan in plans)
            {
                var item = itemById[plan.Id];
                item.MenuCategoryId = plan.CategoryId;
                item.Name = plan.Name;
                item.Price = plan.Price;
                item.Description = plan.Description;
                item.SortOrder = plan.SortOrder;
                item.ImagePath = plan.ImagePath;
                item.Tag = plan.Tag;
                item.CalorieCount = plan.CalorieCount;
                item.EvaporationDurationMinutes = plan.Duration;
                item.IsAvalable = plan.IsAvailable;
                item.IsActive = plan.IsActive;

                _db.MenuItemIngredients.RemoveRange(item.MenuItemIngredients);
            }

            await _db.SaveChangesAsync(cancellationToken);
            foreach (var plan in plans)
            {
                foreach (var ingredientName in plan.IngredientNames)
                {
                    _db.MenuItemIngredients.Add(new MenuItemIngredient
                    {
                        MenuItemId = plan.Id,
                        IngredientId = ingredientByName[NormalizeIngredientName(ingredientName)].Id
                    });
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _menuCache.Invalidate(tenantId.ToString(CultureInfo.InvariantCulture));
            TempData["Success"] = $"تغییرات {plans.Count} آیتم منوی «{TenantName}» ذخیره شد.";
            return RedirectToPage("/Admin/BulkMenuEdit", new { tenantId });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            Errors.Add("ذخیره در دیتابیس انجام نشد؛ اطلاعات را بررسی کن و دوباره تلاش کن.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUploadImageAsync(int tenantId, IFormFile? image, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId, cancellationToken)) return NotFound();
        if (image == null || image.Length == 0) return BadRequest(new { error = "فایل تصویر انتخاب نشده است." });
        try
        {
            _imageStorage.ValidateMaximumSize(image);
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".gif"))
            return BadRequest(new { error = "فرمت تصویر باید JPG، PNG، WEBP یا GIF باشد." });
        if (!await HasValidImageSignatureAsync(image, extension, cancellationToken))
            return BadRequest(new { error = "محتوای فایل با فرمت تصویر انتخاب‌شده سازگار نیست." });

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var folder = Path.Combine(_environment.WebRootPath, "uploads", "menuimports", tenantId.ToString(CultureInfo.InvariantCulture), "item");
        Directory.CreateDirectory(folder);
        var fullPath = Path.Combine(folder, fileName);
        try
        {
            await using var output = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await image.CopyToAsync(output, cancellationToken);
        }
        catch
        {
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            throw;
        }

        return new JsonResult(new { path = $"/uploads/menuimports/{tenantId}/item/{fileName}" });
    }

    private async Task<bool> LoadPageDataAsync(int tenantId, CancellationToken cancellationToken)
    {
        TenantId = tenantId;
        TenantName = await _db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == tenantId).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        if (TenantName.Length == 0) return false;

        var categories = await _db.MenuCategories.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken);
        Categories = BuildCategoryOptions(categories);
        IngredientNames = await _db.Ingredients.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.Name).Select(x => x.Name).ToListAsync(cancellationToken);
        return true;
    }

    private static List<CategoryOption> BuildCategoryOptions(List<MenuCategory> categories)
    {
        var byId = categories.ToDictionary(x => x.Id);
        var result = new List<CategoryOption>();
        foreach (var category in categories)
        {
            var parts = new Stack<string>();
            var current = category;
            var seen = new HashSet<int>();
            while (current != null && seen.Add(current.Id))
            {
                parts.Push(Clean(current.Title));
                current = current.ParentId.HasValue && byId.TryGetValue(current.ParentId.Value, out var parent) ? parent : null!;
            }
            var path = string.Join(" > ", parts);
            if (path.Length > 0) result.Add(new CategoryOption(category.Id, path));
        }
        return result.OrderBy(x => x.Path, StringComparer.CurrentCulture).ToList();
    }

    private static string[] ParseIngredientNames(string? value) => (value ?? string.Empty)
        .Split(new[] { ',', '،', ';', '؛', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .DistinctBy(NormalizeIngredientName, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private static decimal? ParsePrice(string? value)
    {
        var clean = NormalizeDigits(value).Replace("تومان", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out var price)) return price;
        if (decimal.TryParse(clean, NumberStyles.Number, CultureInfo.GetCultureInfo("fa-IR"), out price)) return price;
        return null;
    }

    private int? ParseNonNegativeInt(string? value, int row, string label)
    {
        if (int.TryParse(NormalizeDigits(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 0) return number;
        Errors.Add($"ردیف {row + 1}: {label} باید عدد صفر یا بزرگ‌تر باشد.");
        return null;
    }

    private int? ParseNullableInt(string? value, int row, string label)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (int.TryParse(NormalizeDigits(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number;
        Errors.Add($"ردیف {row + 1}: {label} باید عدد صحیح باشد.");
        return null;
    }

    private static bool TryParseBoolean(string? value, out bool result)
    {
        var clean = Normalize(value);
        if (clean is "true" or "1" or "بله" or "فعال" or "موجود") { result = true; return true; }
        if (clean is "false" or "0" or "خیر" or "غیرفعال" or "ناموجود") { result = false; return true; }
        result = false;
        return false;
    }

    private static bool ValidateImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        var value = path.Trim();
        if (value.Length > 500 || value.Any(char.IsControl) || value.Contains('\\') || value.Contains("..", StringComparison.Ordinal)) return false;
        if (value.StartsWith("/", StringComparison.Ordinal)) return !value.StartsWith("//", StringComparison.Ordinal);
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, string extension, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        return extension switch
        {
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            ".png" => read >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".gif" => read >= 6 && System.Text.Encoding.ASCII.GetString(header, 0, 6) is "GIF87a" or "GIF89a",
            ".webp" => read >= 12 && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP",
            _ => false
        };
    }

    private static string NormalizeDigits(string? value)
    {
        var chars = (value ?? string.Empty).ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '۰' and <= '۹') chars[i] = (char)('0' + chars[i] - '۰');
            else if (chars[i] is >= '٠' and <= '٩') chars[i] = (char)('0' + chars[i] - '٠');
        }
        return new string(chars);
    }

    private static string NormalizeIngredientName(string? value) => Normalize(value);
    private static string Normalize(string? value) => Clean(value).Replace('ي', 'ی').Replace('ك', 'ک').ToLowerInvariant();
    private static string Clean(string? value) => (value ?? string.Empty).Trim();
    private static string? CleanOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class EditInput
    {
        public List<EditItemRow> Items { get; set; } = new();
    }

    public sealed class EditItemRow
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string? Name { get; set; }
        public string? Price { get; set; }
        public string? Description { get; set; }
        public string? SortOrder { get; set; }
        public string? ImagePath { get; set; }
        public string? Tag { get; set; }
        public string? CalorieCount { get; set; }
        public string? EvaporationDurationMinutes { get; set; }
        public string? IsAvailable { get; set; }
        public string? IsActive { get; set; }
        public string? Ingredients { get; set; }
    }

    public sealed record CategoryOption(int Id, string Path);
    private sealed record EditItemPlan(int Id, int CategoryId, string Name, decimal Price, string? Description, int SortOrder,
        string? ImagePath, string? Tag, string? CalorieCount, int? Duration, bool IsAvailable, bool IsActive, string[] IngredientNames);
}
