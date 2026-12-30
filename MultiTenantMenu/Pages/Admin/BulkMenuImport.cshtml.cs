using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Pages.Admin.MenuItems;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin;

[RequestFormLimits(ValueCountLimit = 60000, MultipartBodyLengthLimit = 12 * 1024 * 1024)]
public sealed class BulkMenuImportModel : PageModel
{
    private const int MaxCategoryRows = 500;
    private const int MaxItemRows = 5000;
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;

    public BulkMenuImportModel(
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
    public ImportInput Input { get; set; } = new();

    public int TenantId { get; private set; }
    public string TenantName { get; private set; } = string.Empty;
    public List<string> ExistingCategoryPaths { get; private set; } = new();
    public List<string> ExistingIngredientNames { get; private set; } = new();
    public List<string> Errors { get; private set; } = new();
    public bool HasPreview { get; private set; }
    public int NewCategoryCount { get; private set; }
    public int ExistingCategoryCount { get; private set; }
    public int ItemCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(int tenantId)
    {
        if (!await LoadPageDataAsync(tenantId)) return NotFound();
        EnsureRows();
        return Page();
    }

    public async Task<IActionResult> OnPostLoadWorkbookAsync(int tenantId, IFormFile? workbook, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId)) return NotFound();
        if (workbook == null || workbook.Length == 0)
            Errors.Add("یک فایل Excel با فرمت xlsx انتخاب کن.");
        else if (!Path.GetExtension(workbook.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            Errors.Add("فقط فایل Excel با پسوند xlsx پشتیبانی می‌شود.");
        else
        {
            try
            {
                var workbookData = await OpenXmlWorkbookReader.ReadAsync(workbook, cancellationToken);
                Input = new ImportInput
                {
                    Categories = ParseCategorySheet(workbookData.Categories, Errors),
                    Items = ParseItemSheet(workbookData.Items, Errors)
                };
                ModelState.Clear();
                if (Errors.Count == 0)
                {
                    HasPreview = true;
                    await ValidateInputAsync(tenantId);
                }
            }
            catch (InvalidDataException ex)
            {
                Errors.Add(ex.Message);
            }
            catch (IOException)
            {
                Errors.Add("خواندن فایل Excel انجام نشد؛ فایل را بررسی و دوباره انتخاب کن.");
            }
        }

        EnsureRows();
        return Page();
    }

    public async Task<IActionResult> OnPostUploadImageAsync(int tenantId, string? kind, IFormFile? image, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId)) return NotFound();
        if (kind is not ("category" or "item")) return BadRequest(new { error = "نوع تصویر معتبر نیست." });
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
        var folder = Path.Combine(_environment.WebRootPath, "uploads", "menuimports", tenantId.ToString(CultureInfo.InvariantCulture), kind);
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

        return new JsonResult(new { path = $"/uploads/menuimports/{tenantId}/{kind}/{fileName}" });
    }

    public async Task<IActionResult> OnPostSaveAsync(int tenantId, CancellationToken cancellationToken)
    {
        if (!await LoadPageDataAsync(tenantId)) return NotFound();
        HasPreview = true;
        var plan = await ValidateInputAsync(tenantId);
        if (Errors.Count > 0 || plan == null)
        {
            EnsureRows();
            return Page();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var categoryEntities = new Dictionary<string, MenuCategory>(StringComparer.OrdinalIgnoreCase);
            foreach (var reference in plan.Paths.Values.Where(x => x.ExistingId.HasValue))
                categoryEntities[NormalizePath(reference.Path)] = new MenuCategory { Id = reference.ExistingId!.Value };

            foreach (var category in plan.NewCategories)
            {
                var entity = new MenuCategory
                {
                    TenantId = tenantId,
                    Title = category.Title,
                    SortOrder = category.SortOrder,
                    ImagePath = category.ImagePath,
                    IsActive = category.IsActive
                };
                if (category.ParentPath != null)
                {
                    var parent = categoryEntities[NormalizePath(category.ParentPath)];
                    if (parent.Id > 0) entity.ParentId = parent.Id;
                    else entity.Parent = parent;
                }
                _db.MenuCategories.Add(entity);
                categoryEntities[NormalizePath(category.Path)] = entity;
            }

            if (plan.NewCategories.Count > 0)
                await _db.SaveChangesAsync(cancellationToken);

            var ingredientByName = (await _db.Ingredients.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).ToListAsync(cancellationToken))
                .GroupBy(x => NormalizeIngredientName(x.Name), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
            foreach (var name in plan.Items.SelectMany(x => x.IngredientNames).DistinctBy(NormalizeIngredientName, StringComparer.OrdinalIgnoreCase))
            {
                var key = NormalizeIngredientName(name);
                if (ingredientByName.ContainsKey(key)) continue;
                var ingredient = new Ingredient { TenantId = tenantId, Name = name, IsActive = true };
                _db.Ingredients.Add(ingredient);
                ingredientByName[key] = ingredient;
            }
            if (_db.ChangeTracker.Entries<Ingredient>().Any(x => x.State == EntityState.Added))
                await _db.SaveChangesAsync(cancellationToken);

            foreach (var item in plan.Items)
            {
                var entity = new MenuItem
                {
                    TenantId = tenantId,
                    MenuCategoryId = categoryEntities[NormalizePath(item.CategoryPath)].Id,
                    Name = item.Name,
                    Description = item.Description,
                    Price = item.Price,
                    ImagePath = item.ImagePath,
                    Tag = item.Tag,
                    CalorieCount = item.CalorieCount,
                    EvaporationDurationMinutes = item.Duration,
                    SortOrder = item.SortOrder,
                    IsAvalable = item.IsAvailable,
                    IsActive = item.IsActive
                };
                foreach (var ingredientName in item.IngredientNames)
                {
                    entity.MenuItemIngredients.Add(new MenuItemIngredient
                    {
                        IngredientId = ingredientByName[NormalizeIngredientName(ingredientName)].Id
                    });
                }
                _db.MenuItems.Add(entity);
            }
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _menuCache.Invalidate(tenantId.ToString(CultureInfo.InvariantCulture));
            TempData["Success"] = $"{plan.NewCategories.Count} دستهٔ تازه و {plan.Items.Count} آیتم برای «{TenantName}» ثبت شد.";
            return RedirectToPage("/Admin/Tenants/Index");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            Errors.Add("ذخیره در دیتابیس انجام نشد؛ اطلاعات را بررسی کن و دوباره پیش‌نمایش بگیر.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        EnsureRows();
        return Page();
    }

    private async Task<bool> LoadPageDataAsync(int tenantId)
    {
        TenantId = tenantId;
        TenantName = await _db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == tenantId).Select(x => x.Name).FirstOrDefaultAsync() ?? string.Empty;
        if (TenantName.Length == 0) return false;

        var categories = await _db.MenuCategories.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).ToListAsync();
        ExistingCategoryPaths = BuildExistingPaths(categories).Values.Select(x => x.Path)
            .OrderBy(x => x, StringComparer.CurrentCulture).ToList();
        ExistingIngredientNames = await _db.Ingredients.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).OrderBy(x => x.Name).Select(x => x.Name).ToListAsync();
        return true;
    }

    private async Task<ImportPlan?> ValidateInputAsync(int tenantId)
    {
        Errors.Clear();
        Input ??= new ImportInput();
        Input.Categories ??= new List<CategoryInputRow>();
        Input.Items ??= new List<ItemInputRow>();
        var categoryRows = Input.Categories.Where(x => !x.IsEmpty).ToList();
        var itemRows = Input.Items.Where(x => !x.IsEmpty).ToList();
        if (categoryRows.Count > MaxCategoryRows || itemRows.Count > MaxItemRows)
            Errors.Add($"حداکثر {MaxCategoryRows} دسته و {MaxItemRows} آیتم در هر بار قابل ورود است.");
        if (itemRows.Count == 0) Errors.Add("حداقل یک آیتم منو لازم است.");

        var existingCategories = await _db.MenuCategories.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).ToListAsync();
        var paths = BuildExistingPaths(existingCategories);
        var titleIndex = BuildTitleIndex(paths);
        var newCategories = new List<CategoryPlan>();
        var submittedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matchedExisting = 0;

        for (var i = 0; i < categoryRows.Count; i++)
        {
            var row = categoryRows[i];
            var title = Clean(row.Title);
            if (title.Length == 0) { Errors.Add($"دستهٔ ردیف {i + 1}: نام دسته لازم است."); continue; }
            if (title.Length > 200) { Errors.Add($"دستهٔ «{title}»: نام بیشتر از ۲۰۰ نویسه است."); continue; }
            var parentPath = ResolvePath(row.ParentPath, paths, titleIndex, allowEmpty: true, out var parentError);
            if (parentError != null) { Errors.Add($"دستهٔ «{title}»: {parentError}"); continue; }
            var fullPath = parentPath == null ? title : $"{parentPath} > {title}";
            var pathKey = NormalizePath(fullPath);
            if (!submittedPaths.Add(pathKey)) { Errors.Add($"مسیر دستهٔ «{fullPath}» در ورودی تکراری است."); continue; }
            if (paths.TryGetValue(pathKey, out var current) && current.ExistingId.HasValue) { matchedExisting++; continue; }

            var sort = ParseOptionalInt(row.SortOrder, i, "ترتیب دسته", Errors) ?? i;
            var active = ParseBoolean(row.IsActive, true, i, "وضعیت دسته", Errors);
            if (!ValidateImagePath(row.ImagePath)) { Errors.Add($"دستهٔ «{title}»: مسیر تصویر معتبر نیست."); continue; }
            var category = new CategoryPlan(fullPath, title, parentPath, sort, CleanOptional(row.ImagePath), active);
            newCategories.Add(category);
            paths[pathKey] = new CategoryReference(fullPath, null);
            AddTitle(titleIndex, title, fullPath);
        }

        var existingItems = await _db.MenuItems.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId).Select(x => new { x.MenuCategoryId, x.Name }).ToListAsync();
        var existingIdByPath = paths.Where(x => x.Value.ExistingId.HasValue)
            .ToDictionary(x => x.Key, x => x.Value.ExistingId!.Value, StringComparer.OrdinalIgnoreCase);
        var submittedItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<ItemPlan>();

        for (var i = 0; i < itemRows.Count; i++)
        {
            var row = itemRows[i];
            var name = Clean(row.Name);
            if (name.Length == 0) { Errors.Add($"آیتم ردیف {i + 1}: عنوان لازم است."); continue; }
            if (name.Length > 200) { Errors.Add($"آیتم «{name}»: عنوان بیشتر از ۲۰۰ نویسه است."); continue; }
            var categoryPath = ResolvePath(row.CategoryPath, paths, titleIndex, allowEmpty: false, out var categoryError);
            if (categoryPath == null) { Errors.Add($"آیتم «{name}»: {categoryError}"); continue; }
            var price = ParsePrice(row.Price);
            if (!price.HasValue || price.Value < 0) { Errors.Add($"آیتم «{name}»: قیمت باید عدد صفر یا بزرگ‌تر باشد."); continue; }

            var key = NormalizePath(categoryPath) + "\u001f" + Normalize(name);
            if (!submittedItems.Add(key)) { Errors.Add($"آیتم «{name}» برای دستهٔ «{categoryPath}» در ورودی تکراری است."); continue; }
            if (existingIdByPath.TryGetValue(NormalizePath(categoryPath), out var categoryId) &&
                existingItems.Any(x => x.MenuCategoryId == categoryId && Normalize(x.Name) == Normalize(name)))
            { Errors.Add($"آیتم «{name}» از قبل در دستهٔ «{categoryPath}» وجود دارد؛ ردیف تکراری ذخیره نمی‌شود."); continue; }

            var sort = ParseOptionalInt(row.SortOrder, i, "ترتیب آیتم", Errors) ?? i;
            var available = ParseBoolean(row.IsAvailable, true, i, "وضعیت موجودی", Errors);
            var active = ParseBoolean(row.IsActive, true, i, "وضعیت آیتم", Errors);
            var duration = ParseNullableInt(row.EvaporationDurationMinutes, i, "زمان آماده‌سازی", Errors);
            if (duration < 0) { Errors.Add($"آیتم «{name}»: زمان آماده‌سازی نمی‌تواند منفی باشد."); continue; }
            if (row.Description?.Length > 2000 || row.ImagePath?.Length > 500 || row.Tag?.Length > 100 || row.CalorieCount?.Length > 50)
            { Errors.Add($"آیتم «{name}»: طول توضیحات، مسیر تصویر، تگ یا کالری از حد مجاز بیشتر است."); continue; }
            if (!ValidateImagePath(row.ImagePath)) { Errors.Add($"آیتم «{name}»: مسیر تصویر معتبر نیست."); continue; }

            var ingredientNames = ParseIngredientNames(row.Ingredients);
            var invalidIngredient = ingredientNames.FirstOrDefault(x => x.Length > 100);
            if (invalidIngredient != null) { Errors.Add($"آیتم «{name}»: نام هر مادهٔ تشکیل‌دهنده حداکثر ۱۰۰ نویسه است."); continue; }

            items.Add(new ItemPlan(categoryPath, name, price.Value, CleanOptional(row.Description), sort, CleanOptional(row.ImagePath),
                CleanOptional(row.Tag), CleanOptional(row.CalorieCount), duration, available, active, ingredientNames));
        }

        NewCategoryCount = newCategories.Count;
        ExistingCategoryCount = matchedExisting;
        ItemCount = items.Count;
        if (Errors.Count > 0) return null;
        return new ImportPlan(newCategories, items, paths);
    }

    private static Dictionary<string, CategoryReference> BuildExistingPaths(List<MenuCategory> categories)
    {
        var byId = categories.ToDictionary(x => x.Id);
        var paths = new Dictionary<string, CategoryReference>(StringComparer.OrdinalIgnoreCase);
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
            if (path.Length > 0) paths[NormalizePath(path)] = new CategoryReference(path, category.Id);
        }
        return paths;
    }

    private static Dictionary<string, List<string>> BuildTitleIndex(Dictionary<string, CategoryReference> paths)
    {
        var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in paths.Values) AddTitle(index, category.Path.Split('>').Last().Trim(), category.Path);
        return index;
    }

    private static void AddTitle(Dictionary<string, List<string>> index, string title, string path)
    {
        var key = Normalize(title);
        if (!index.TryGetValue(key, out var values)) index[key] = values = new List<string>();
        if (!values.Contains(path, StringComparer.OrdinalIgnoreCase)) values.Add(path);
    }

    private static string? ResolvePath(string? input, Dictionary<string, CategoryReference> paths,
        Dictionary<string, List<string>> titleIndex, bool allowEmpty, out string? error)
    {
        error = null;
        var clean = Clean(input);
        if (clean.Length == 0)
        {
            if (!allowEmpty) error = "مسیر دسته لازم است.";
            return null;
        }
        if (paths.TryGetValue(NormalizePath(clean), out var category)) return category.Path;
        if (!clean.Contains('>') && titleIndex.TryGetValue(Normalize(clean), out var matches))
        {
            if (matches.Count == 1) return matches[0];
            error = $"نام «{clean}» مبهم است؛ مسیر کامل مثل «نوشیدنی > قهوه» را انتخاب کن.";
            return null;
        }
        error = $"دستهٔ «{clean}» در همین tenant پیدا نشد؛ مسیر کامل را وارد کن یا ابتدا آن را در جدول دسته‌ها اضافه کن.";
        return null;
    }

    private static List<CategoryInputRow> ParseCategorySheet(List<string[]> rows, List<string> errors)
    {
        var result = new List<CategoryInputRow>();
        if (rows.Count == 0) return result;
        var columns = HeaderMap(rows[0]);
        int Col(params string[] names) => FindColumn(columns, names);
        var title = Col("نام دسته", "عنوان دسته", "عنوان", "category", "title");
        if (title < 0) { errors.Add("در شیت دسته‌بندی‌ها ستون «نام دسته» لازم است."); return result; }
        var parent = Col("مسیر والد", "نام والد", "والد", "parent path", "parent");
        var sort = Col("ترتیب نمایش", "ترتیب", "sort order", "sort");
        var image = Col("مسیر تصویر", "مسیر عکس", "تصویر", "image path", "image");
        var active = Col("فعال", "وضعیت", "active", "is active");
        foreach (var row in rows.Skip(1))
        {
            string At(int column) => column >= 0 && column < row.Length ? row[column] : string.Empty;
            var item = new CategoryInputRow { Title = At(title), ParentPath = At(parent), SortOrder = At(sort), ImagePath = At(image), IsActive = At(active) };
            if (!item.IsEmpty) result.Add(item);
        }
        return result;
    }

    private static List<ItemInputRow> ParseItemSheet(List<string[]> rows, List<string> errors)
    {
        var result = new List<ItemInputRow>();
        if (rows.Count == 0) return result;
        var columns = HeaderMap(rows[0]);
        int Col(params string[] names) => FindColumn(columns, names);
        var name = Col("عنوان", "نام آیتم", "نام محصول", "item", "name", "title");
        var category = Col("مسیر دسته", "دسته بندی", "دسته", "category path", "category");
        if (name < 0 || category < 0) { errors.Add("در شیت آیتم‌ها ستون‌های «عنوان» و «مسیر دسته» لازم است."); return result; }
        var price = Col("قیمت", "price"); var description = Col("توضیحات", "description");
        var sort = Col("ترتیب نمایش", "ترتیب", "sort order", "sort"); var image = Col("مسیر تصویر", "مسیر عکس", "تصویر", "image path", "image");
        var tag = Col("برچسب", "تگ", "tag"); var calories = Col("کالری", "calorie count", "calories");
        var ingredients = Col("مواد تشکیل دهنده", "مواد تشکیل‌دهنده", "محتویات غذا", "محتویات", "ingredients", "ingredient");
        var duration = Col("زمان آماده سازی", "زمان آماده‌سازی", "زمان دقیق", "duration");
        var available = Col("موجود", "موجود بودن", "available", "is available"); var active = Col("فعال", "وضعیت", "active", "is active");
        foreach (var row in rows.Skip(1))
        {
            string At(int column) => column >= 0 && column < row.Length ? row[column] : string.Empty;
            var item = new ItemInputRow
            {
                Name = At(name), CategoryPath = At(category), Price = At(price), Description = At(description), SortOrder = At(sort),
                ImagePath = At(image), Tag = At(tag), CalorieCount = At(calories), EvaporationDurationMinutes = At(duration),
                IsAvailable = At(available), IsActive = At(active), Ingredients = At(ingredients)
            };
            if (!item.IsEmpty) result.Add(item);
        }
        return result;
    }

    private static Dictionary<string, int> HeaderMap(string[] row)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < row.Length; i++) map[NormalizeHeader(row[i])] = i;
        return map;
    }

    private static int FindColumn(Dictionary<string, int> map, params string[] names)
    {
        foreach (var name in names)
            if (map.TryGetValue(NormalizeHeader(name), out var column)) return column;
        return -1;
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

    private static int? ParseOptionalInt(string? value, int row, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (int.TryParse(NormalizeDigits(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 0) return number;
        errors.Add($"ردیف {row + 1}: {label} باید عدد صفر یا بزرگ‌تر باشد.");
        return null;
    }

    private static int? ParseNullableInt(string? value, int row, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (int.TryParse(NormalizeDigits(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number;
        errors.Add($"ردیف {row + 1}: {label} باید عدد صحیح باشد.");
        return null;
    }

    private static decimal? ParsePrice(string? value)
    {
        var clean = NormalizeDigits(value).Replace("تومان", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out var price)) return price;
        if (decimal.TryParse(clean, NumberStyles.Number, CultureInfo.GetCultureInfo("fa-IR"), out price)) return price;
        return null;
    }

    private static bool ParseBoolean(string? value, bool defaultValue, int row, string label, List<string> errors)
    {
        var clean = Normalize(value);
        if (clean.Length == 0) return defaultValue;
        if (clean is "1" or "true" or "yes" or "فعال" or "بله" or "موجود") return true;
        if (clean is "0" or "false" or "no" or "غیرفعال" or "خیر" or "ناموجود" or "نا موجود") return false;
        errors.Add($"ردیف {row + 1}: مقدار {label} معتبر نیست؛ بله یا خیر را انتخاب کن.");
        return defaultValue;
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

    private static string NormalizeHeader(string? value) => Normalize(value).Replace(" ", string.Empty).Replace("‌", string.Empty);
    private static string NormalizeIngredientName(string? value) => Normalize(value);
    private static List<string> ParseIngredientNames(string? value) => (value ?? string.Empty)
        .Split(new[] { ',', '،', ';', '؛', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .DistinctBy(NormalizeIngredientName, StringComparer.OrdinalIgnoreCase)
        .ToList();
    private static string NormalizePath(string? value) => string.Join(" > ", Clean(value).Split('>').Select(Normalize).Where(x => x.Length > 0));
    private static string Normalize(string? value) => Clean(value).Replace('ي', 'ی').Replace('ك', 'ک').ToLowerInvariant();
    private static string Clean(string? value) => (value ?? string.Empty).Trim();
    private static string? CleanOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void EnsureRows()
    {
        Input ??= new ImportInput();
        Input.Categories ??= new List<CategoryInputRow>();
        Input.Items ??= new List<ItemInputRow>();
        if (Input.Categories.Count == 0) Input.Categories.Add(new CategoryInputRow());
        if (Input.Items.Count == 0) Input.Items.Add(new ItemInputRow());
    }

    public sealed class ImportInput
    {
        public List<CategoryInputRow> Categories { get; set; } = new();
        public List<ItemInputRow> Items { get; set; } = new();
    }

    public sealed class CategoryInputRow
    {
        public string? Title { get; set; }
        public string? ParentPath { get; set; }
        public string? SortOrder { get; set; }
        public string? ImagePath { get; set; }
        public string? IsActive { get; set; }
        public bool IsEmpty => new[] { Title, ParentPath, SortOrder, ImagePath }.All(string.IsNullOrWhiteSpace);
    }

    public sealed class ItemInputRow
    {
        public string? Name { get; set; }
        public string? CategoryPath { get; set; }
        public string? Price { get; set; }
        public string? Description { get; set; }
        public string? SortOrder { get; set; }
        public string? ImagePath { get; set; }
        public string? Tag { get; set; }
        public string? CalorieCount { get; set; }
        public string? EvaporationDurationMinutes { get; set; }
        public string? Ingredients { get; set; }
        public string? IsAvailable { get; set; }
        public string? IsActive { get; set; }
        public bool IsEmpty => new[] { Name, CategoryPath, Price, Description, SortOrder, ImagePath, Tag, CalorieCount, EvaporationDurationMinutes, Ingredients }.All(string.IsNullOrWhiteSpace);
    }

    private sealed record CategoryReference(string Path, int? ExistingId);
    private sealed record CategoryPlan(string Path, string Title, string? ParentPath, int SortOrder, string? ImagePath, bool IsActive);
    private sealed record ItemPlan(string CategoryPath, string Name, decimal Price, string? Description, int SortOrder,
        string? ImagePath, string? Tag, string? CalorieCount, int? Duration, bool IsAvailable, bool IsActive, List<string> IngredientNames);
    private sealed record ImportPlan(List<CategoryPlan> NewCategories, List<ItemPlan> Items, Dictionary<string, CategoryReference> Paths);
}
