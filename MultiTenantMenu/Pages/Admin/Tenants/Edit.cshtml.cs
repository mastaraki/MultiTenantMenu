using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly TenantMenuCache _menuCache;
    private readonly MenuImageStorageService _imageStorage;

    public EditModel(
        AppDbContext db,
        IWebHostEnvironment env,
        TenantMenuCache menuCache,
        MenuImageStorageService imageStorage)
    {
        _db = db;
        _env = env;
        _menuCache = menuCache;
        _imageStorage = imageStorage;
    }

    [BindProperty]
    public TenantEditDto TenantDto { get; set; } = new();

    public SelectList ThemeList { get; set; } = default!;
    public SelectList PlanList { get; set; } = default!;

    // قابلیتهای پلنِ انتخابشده (برای نمایش/غیرفعال کردن در فرم و اعتبارسنجی)
    public bool HasOrderingFeature { get; private set; }
    public bool HasOnlinePaymentFeature { get; private set; }
    public bool HasPerTableQrFeature { get; private set; }

    // ترتیب ثابت ردیفهای تنظیمات سفارش
    private static readonly Data.Entities.OrderType[] SettingOrder =
    {
        Data.Entities.OrderType.DineIn,
        Data.Entities.OrderType.Takeaway,
        Data.Entities.OrderType.Delivery
    };

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var tenant = await _db.Tenants
    .IgnoreQueryFilters()
    .AsNoTracking()
    .Include(t => t.OrderSettings)
    .FirstOrDefaultAsync(x => x.Id == id);

        if (tenant == null)
        {
            TempData["Error"] = "تننت مورد نظر یافت نشد.";
            return RedirectToPage("./Index");
        }

        TenantDto = MapToDto(tenant);
        EnsureThreeRows();
        await LoadLookupsAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید.";
            await LoadLookupsAsync();
            return Page();
        }

        try
        {
            _imageStorage.ValidateMaximumSize(TenantDto.Image);
        }
        catch (InvalidDataException ex)
        {
            ModelState.AddModelError("TenantDto.Image", ex.Message);
            await LoadLookupsAsync();
            return Page();
        }

        // ۰. اعتبارسنجی پلن
        var planExists = await _db.Plans.AnyAsync(p => p.Id == TenantDto.PlanId);
        if (!planExists)
        {
            ModelState.AddModelError("TenantDto.PlanId", "پلن انتخابشده معتبر نیست.");
            TempData["Error"] = "پلن انتخابشده معتبر نیست.";
            await LoadLookupsAsync();
            return Page();
        }

        // ۱. دریافت تننت به همراه تنظیمات تم و تنظیمات سفارش فعلی
        var tenant = await _db.Tenants
     .IgnoreQueryFilters()
     .Include(t => t.ThemeSetting)
     .Include(t => t.OrderSettings)
     .FirstOrDefaultAsync(x => x.Id == TenantDto.Id);


        if (tenant == null)
        {
            TempData["Error"] = "تننت یافت نشد.";
            return RedirectToPage("./Index");
        }

        if (!await ValidateRouteValuesAsync(tenant))
        {
            TempData["Error"] = "آدرس واردشده قبلاً برای Tenant دیگری استفاده شده است.";
            await LoadLookupsAsync();
            return Page();
        }

        // ۲. اعتبارسنجی تنظیمات سفارش بر اساس قابلیتهای پلن انتخابشده
        EnsureThreeRows();
        await LoadFeatureFlagsAsync(TenantDto.PlanId);

        for (int i = 0; i < TenantDto.OrderSettings.Count; i++)
        {
            var row = TenantDto.OrderSettings[i];

            // تمیزکاری مقادیر غیرمرتبط
            if (row.OrderType != Data.Entities.OrderType.DineIn)
                row.TableMode = null;

            if (!row.IsEnabled)
            {
                // ردیف غیرفعال نیازی به تنظیمات پرداخت/میز ندارد
                row.PaymentMode = Data.Entities.PaymentMode.NoOnlinePayment;
                row.RequirePhoneVerification = false;
                row.TableMode = null;
                continue;
            }

            // ردیف فعال: بررسی قابلیت سفارشگیری
            if (!HasOrderingFeature)
            {
                ModelState.AddModelError($"TenantDto.OrderSettings[{i}].IsEnabled",
                    "پلن انتخابشده قابلیت سفارشگیری ندارد.");
                continue;
            }

            // پرداخت آنلاین فقط با قابلیت مربوطه
            if (row.PaymentMode != Data.Entities.PaymentMode.NoOnlinePayment && !HasOnlinePaymentFeature)
            {
                ModelState.AddModelError($"TenantDto.OrderSettings[{i}].PaymentMode",
                    "پلن انتخابشده امکان پرداخت آنلاین ندارد.");
            }

            // سر میز: اگر TableMode خالی بود، پیشفرض ManualEntry
            if (row.OrderType == Data.Entities.OrderType.DineIn)
            {
                if (row.TableMode == null)
                    row.TableMode = Data.Entities.TableMode.ManualEntry;

                if (row.TableMode == Data.Entities.TableMode.FromQr && !HasPerTableQrFeature)
                {
                    ModelState.AddModelError($"TenantDto.OrderSettings[{i}].TableMode",
                        "پلن انتخابشده امکان QR سر میز را ندارد.");
                }
            }
        }

        // ۳. بررسی تغییر تم
        if (tenant.ThemeId != TenantDto.ThemeId)
        {
            var newTheme = await _db.Themes
                .AsNoTracking()
                .Include(t => t.DefaultSetting)
                .FirstOrDefaultAsync(t => t.Id == TenantDto.ThemeId && t.IsActive);

            if (newTheme == null)
            {
                ModelState.AddModelError("TenantDto.ThemeId", "تم انتخابشده معتبر یا فعال نیست.");
                TempData["Error"] = "تم انتخابشده معتبر نیست.";
                await LoadLookupsAsync();
                return Page();
            }

            // بازنویسی تنظیمات با تم جدید
            var defaults = newTheme.DefaultSetting;
            if (tenant.ThemeSetting == null)
            {
                tenant.ThemeSetting = new Data.Entities.TenantThemeSetting
                {
                    TenantId = tenant.Id
                };
            }

            tenant.ThemeSetting.PrimaryColor = defaults?.PrimaryColor;
            tenant.ThemeSetting.SecondaryColor = defaults?.SecondaryColor;
            tenant.ThemeSetting.GlassColor = defaults?.GlassColor;
            tenant.ThemeSetting.PrimaryFontColor = defaults?.PrimaryFontColor;
            tenant.ThemeSetting.SecondaryFontColor = defaults?.SecondaryFontColor;
            tenant.ThemeSetting.BackgroundColor = defaults?.BackgroundColor;
            tenant.ThemeSetting.CardColor = defaults?.CardColor;
            tenant.ThemeSetting.FontFamily = defaults?.FontFamily;
            tenant.ThemeSetting.BackgroundImage = defaults?.BackgroundImage;
            tenant.ThemeSetting.DarkMode = defaults?.DarkMode ?? newTheme.IsDark;
            tenant.ThemeSetting.CustomCss = defaults?.CustomCss;

            tenant.ThemeId = newTheme.Id;
        }

        // اگر بعد از اعتبارسنجی خطایی در تنظیمات سفارش هست، فرم را با همان دادهها برگردان
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید.";
            await LoadLookupsAsync();
            return Page();
        }

        // مسیرهای قبلی را قبل از تغییر نگه می‌داریم تا لینک‌ها و QRهای قدیمی معتبر بمانند.
        await PreservePreviousRoutesAsync(tenant);

        // ۴. بهروزرسانی مشخصات متنی + پلن
        UpdateEntity(tenant);
        tenant.PlanId = TenantDto.PlanId;

        // ۵. اعمال تنظیمات سفارش (Upsert روی سه ردیف)
        ApplyOrderSettings(tenant);

        // ۶. مدیریت تصویر و تراکنش
        string? newUploadedFilePath = null;
        string? oldFilePathToDelete = null;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
            {
                string folder = Path.Combine(_env.WebRootPath, "uploads", "tenants", tenant.Id.ToString());
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
                newUploadedFilePath = Path.Combine(folder, fileName);

                await using (var stream = new FileStream(newUploadedFilePath, FileMode.Create))
                {
                    await TenantDto.Image.CopyToAsync(stream);
                }

                if (!string.IsNullOrEmpty(tenant.ImagePath))
                {
                    oldFilePathToDelete = Path.Combine(_env.WebRootPath, tenant.ImagePath.TrimStart('/'));
                }

                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            // پاک کردن کش فقط همین تننت
            _menuCache.Invalidate(tenant.Id.ToString());

            if (oldFilePathToDelete != null && System.IO.File.Exists(oldFilePathToDelete))
            {
                System.IO.File.Delete(oldFilePathToDelete);
            }

            TempData["Success"] = "تغییرات با موفقیت ذخیره شد.";
            return RedirectToPage("./Index");
        }
        catch
        {
            await transaction.RollbackAsync();

            if (newUploadedFilePath != null && System.IO.File.Exists(newUploadedFilePath))
            {
                System.IO.File.Delete(newUploadedFilePath);
            }

            throw;
        }
    }

    // ───────────────────────── کمکیها ─────────────────────────

    private async Task LoadLookupsAsync()
    {
        ThemeList = new SelectList(
            await _db.Themes.Where(t => t.IsActive).AsNoTracking().ToListAsync(),
            "Id",
            "Name",
            TenantDto.ThemeId
        );

        PlanList = new SelectList(
            await _db.Plans.AsNoTracking().OrderBy(p => p.Id).ToListAsync(),
            "Id",
            "Name",
            TenantDto.PlanId
        );

        await LoadFeatureFlagsAsync(TenantDto.PlanId);
    }

    private async Task LoadFeatureFlagsAsync(int planId)
    {
        var keys = await _db.PlanFeatures
            .AsNoTracking()
            .Where(pf => pf.PlanId == planId)
            .Select(pf => pf.Feature.Key)
            .ToListAsync();

        HasOrderingFeature = keys.Contains(Data.Entities.FeatureKeys.Ordering);
        HasOnlinePaymentFeature = keys.Contains(Data.Entities.FeatureKeys.OnlinePayment);
        HasPerTableQrFeature = keys.Contains(Data.Entities.FeatureKeys.PerTableQr);
    }

    private void EnsureThreeRows()
    {
        if (TenantDto.OrderSettings == null)
            TenantDto.OrderSettings = new List<TenantOrderSettingDto>();

        var ordered = new List<TenantOrderSettingDto>();
        foreach (var type in SettingOrder)
        {
            var row = TenantDto.OrderSettings.FirstOrDefault(s => s.OrderType == type);
            if (row == null)
            {
                row = new TenantOrderSettingDto
                {
                    OrderType = type,
                    IsEnabled = false,
                    PaymentMode = Data.Entities.PaymentMode.NoOnlinePayment,
                    RequirePhoneVerification = false,
                    TableMode = null
                };
            }
            ordered.Add(row);
        }

        TenantDto.OrderSettings = ordered;
    }

    private void ApplyOrderSettings(Data.Entities.Tenant tenant)
    {
        foreach (var dto in TenantDto.OrderSettings)
        {
            var entity = tenant.OrderSettings.FirstOrDefault(s => s.OrderType == dto.OrderType);
            if (entity == null)
            {
                entity = new Data.Entities.TenantOrderSetting
                {
                    TenantId = tenant.Id,
                    OrderType = dto.OrderType
                };
                tenant.OrderSettings.Add(entity);
                _db.TenantOrderSettings.Add(entity);
            }

            entity.IsEnabled = dto.IsEnabled;
            entity.PaymentMode = dto.IsEnabled
                ? dto.PaymentMode
                : Data.Entities.PaymentMode.NoOnlinePayment;
            entity.RequirePhoneVerification = dto.IsEnabled && dto.RequirePhoneVerification;
            entity.TableMode = dto.IsEnabled && dto.OrderType == Data.Entities.OrderType.DineIn
                ? dto.TableMode
                : null;
        }
    }

    private static TenantEditDto MapToDto(Data.Entities.Tenant tenant)
    {
        return new TenantEditDto
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Slug = tenant.Slug,
            Subdomain = tenant.Subdomain,
            CustomDomain = tenant.CustomDomain,
            Website = tenant.WebSite,
            Instagram = tenant.Instagram,
            Telegram = tenant.Telegram,
            WhatsApp = tenant.WhatsApp,
            Phone = tenant.Phone,
            Address = tenant.Address,
            Description = tenant.Description,
            ThemeId = tenant.ThemeId,
            PlanId = tenant.PlanId,
            IsActive = tenant.IsActive,
            WorkingTimesJson = tenant.WorkingTimesJson,
            CurrentImage = tenant.ImagePath,
            OrderSettings = SettingOrder
                .Select(type =>
                {
                    var s = tenant.OrderSettings.FirstOrDefault(x => x.OrderType == type);
                    return new TenantOrderSettingDto
                    {
                        OrderType = type,
                        IsEnabled = s?.IsEnabled ?? false,
                        PaymentMode = s?.PaymentMode ?? Data.Entities.PaymentMode.NoOnlinePayment,
                        RequirePhoneVerification = s?.RequirePhoneVerification ?? false,
                        TableMode = s?.TableMode
                    };
                })
                .ToList()
        };
    }

    private void UpdateEntity(Data.Entities.Tenant tenant)
    {
        tenant.Name = TenantDto.Name;
        tenant.Slug = TenantRouteNormalizer.NormalizeSlug(TenantDto.Slug);
        tenant.Subdomain = string.IsNullOrWhiteSpace(TenantDto.Subdomain)
            ? null
            : TenantRouteNormalizer.NormalizeSubdomain(TenantDto.Subdomain);
        tenant.CustomDomain = string.IsNullOrWhiteSpace(TenantDto.CustomDomain)
            ? null
            : TenantRouteNormalizer.NormalizeCustomDomain(TenantDto.CustomDomain);
        tenant.WebSite = TenantDto.Website;
        tenant.Instagram = TenantDto.Instagram;
        tenant.Telegram = TenantDto.Telegram;
        tenant.Phone = TenantDto.Phone;
        tenant.Address = TenantDto.Address;
        tenant.WhatsApp = TenantDto.WhatsApp;
        tenant.WorkingTimesJson = TenantDto.WorkingTimesJson;
        tenant.Description = TenantDto.Description;
        tenant.IsActive = TenantDto.IsActive;
        // ThemeId در خود متد OnPost مدیریت شد تا تغییرات تم بررسی شود
        // PlanId هم در OnPost ست شد
    }

    private async Task<bool> ValidateRouteValuesAsync(Data.Entities.Tenant tenant)
    {
        var isValid = true;

        var slug = TenantRouteNormalizer.NormalizeSlug(TenantDto.Slug);
        if (string.IsNullOrWhiteSpace(slug) || await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.Slug, slug, tenant.Id))
        {
            ModelState.AddModelError("TenantDto.Slug", "این اسلاگ قبلاً استفاده شده است.");
            isValid = false;
        }

        var subdomain = string.IsNullOrWhiteSpace(TenantDto.Subdomain)
            ? null
            : TenantRouteNormalizer.NormalizeSubdomain(TenantDto.Subdomain);
        if (!string.IsNullOrWhiteSpace(subdomain) && await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.Subdomain, subdomain, tenant.Id))
        {
            ModelState.AddModelError("TenantDto.Subdomain", "این ساب‌دامین قبلاً استفاده شده است.");
            isValid = false;
        }

        var customDomain = string.IsNullOrWhiteSpace(TenantDto.CustomDomain)
            ? null
            : TenantRouteNormalizer.NormalizeCustomDomain(TenantDto.CustomDomain);
        if (!string.IsNullOrWhiteSpace(customDomain) && await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.CustomDomain, customDomain, tenant.Id))
        {
            ModelState.AddModelError("TenantDto.CustomDomain", "این دامنه قبلاً استفاده شده است.");
            isValid = false;
        }

        return isValid;
    }

    private async Task<bool> IsRouteTakenAsync(
        Data.Entities.TenantRouteType routeType,
        string value,
        int tenantId)
    {
        var currentRouteTaken = routeType switch
        {
            Data.Entities.TenantRouteType.Slug => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Id != tenantId && t.Slug == value),
            Data.Entities.TenantRouteType.Subdomain => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Id != tenantId && t.Subdomain == value),
            Data.Entities.TenantRouteType.CustomDomain => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Id != tenantId && t.CustomDomain == value),
            _ => false
        };

        if (currentRouteTaken)
            return true;

        return await _db.TenantRouteAliases.AnyAsync(a =>
            a.TenantId != tenantId &&
            a.RouteType == routeType &&
            a.Value == value);
    }

    private async Task PreservePreviousRoutesAsync(Data.Entities.Tenant tenant)
    {
        await PreserveRouteAliasAsync(
            tenant.Id,
            Data.Entities.TenantRouteType.Slug,
            tenant.Slug,
            TenantDto.Slug);

        await PreserveRouteAliasAsync(
            tenant.Id,
            Data.Entities.TenantRouteType.Subdomain,
            tenant.Subdomain,
            TenantDto.Subdomain);

        await PreserveRouteAliasAsync(
            tenant.Id,
            Data.Entities.TenantRouteType.CustomDomain,
            tenant.CustomDomain,
            TenantDto.CustomDomain);
    }

    private async Task PreserveRouteAliasAsync(
        int tenantId,
        Data.Entities.TenantRouteType routeType,
        string? previousValue,
        string? nextValue)
    {
        if (string.IsNullOrWhiteSpace(previousValue))
            return;

        var previous = TenantRouteNormalizer.Normalize(routeType, previousValue);
        var next = string.IsNullOrWhiteSpace(nextValue)
            ? string.Empty
            : TenantRouteNormalizer.Normalize(routeType, nextValue);

        if (previous.Length == 0 || string.Equals(previous, next, StringComparison.Ordinal))
            return;

        var alreadySaved = await _db.TenantRouteAliases.AnyAsync(a =>
            a.TenantId == tenantId &&
            a.RouteType == routeType &&
            a.Value == previous);

        if (!alreadySaved)
        {
            _db.TenantRouteAliases.Add(new Data.Entities.TenantRouteAlias
            {
                TenantId = tenantId,
                RouteType = routeType,
                Value = previous,
                CreatedAtUtc = DateTime.UtcNow
            });
        }
    }
}


//public class EditModel : PageModel
//{
//    private readonly AppDbContext _db;
//    private readonly IWebHostEnvironment _env;
//    private readonly TenantMenuCache _menuCache;


//    public EditModel(AppDbContext db, IWebHostEnvironment env, TenantMenuCache menuCache)
//    {
//        _db = db;
//        _env = env;
//        _menuCache = menuCache;
//    }

//    [BindProperty]
//    public TenantEditDto TenantDto { get; set; } = new();

//    public SelectList ThemeList { get; set; } = default!;

//    public async Task<IActionResult> OnGetAsync(int id)
//    {
//        var tenant = await _db.Tenants
//            .AsNoTracking()
//            .FirstOrDefaultAsync(x => x.Id == id);

//        if (tenant == null)
//        {
//            TempData["Error"] = "تننت مورد نظر یافت نشد.";
//            return RedirectToPage("./Index");
//        }

//        TenantDto = MapToDto(tenant);
//        await LoadThemesAsync();

//        return Page();
//    }

//    public async Task<IActionResult> OnPostAsync()
//    {
//        if (!ModelState.IsValid)
//        {
//            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید.";
//            await LoadThemesAsync();
//            return Page();
//        }

//        // ۱. دریافت تننت به همراه تنظیمات تم فعلی آن
//        var tenant = await _db.Tenants
//            .Include(t => t.ThemeSetting)
//            .FirstOrDefaultAsync(x => x.Id == TenantDto.Id);

//        if (tenant == null)
//        {
//            TempData["Error"] = "تننت یافت نشد.";
//            return RedirectToPage("./Index");
//        }

//        // ۲. بررسی تغییر تم
//        if (tenant.ThemeId != TenantDto.ThemeId)
//        {
//            var newTheme = await _db.Themes
//                .AsNoTracking()
//                .Include(t => t.DefaultSetting)
//                .FirstOrDefaultAsync(t => t.Id == TenantDto.ThemeId && t.IsActive);

//            if (newTheme == null)
//            {
//                ModelState.AddModelError("TenantDto.ThemeId", "تم انتخاب‌شده معتبر یا فعال نیست.");
//                await LoadThemesAsync();
//                return Page();
//            }

//            // بازنویسی تنظیمات با تم جدید
//            var defaults = newTheme.DefaultSetting;
//            if (tenant.ThemeSetting == null)
//            {
//                tenant.ThemeSetting = new Data.Entities.TenantThemeSetting
//                {
//                    TenantId = tenant.Id
//                };
//            }

//            tenant.ThemeSetting.PrimaryColor = defaults?.PrimaryColor;
//            tenant.ThemeSetting.SecondaryColor = defaults?.SecondaryColor;
//            tenant.ThemeSetting.BackgroundColor = defaults?.BackgroundColor;
//            tenant.ThemeSetting.CardColor = defaults?.CardColor;
//            tenant.ThemeSetting.FontFamily = defaults?.FontFamily;
//            tenant.ThemeSetting.BackgroundImage = defaults?.BackgroundImage;
//            tenant.ThemeSetting.DarkMode = defaults?.DarkMode ?? newTheme.IsDark;
//            tenant.ThemeSetting.CustomCss = defaults?.CustomCss;

//            tenant.ThemeId = newTheme.Id;
//        }

//        // ۳. به‌روزرسانی سایر مشخصات متنی
//        UpdateEntity(tenant);

//        // ۴. مدیریت تصویر و تراکنش
//        string? newUploadedFilePath = null;
//        string? oldFilePathToDelete = null;

//        await using var transaction = await _db.Database.BeginTransactionAsync();

//        try
//        {
//            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
//            {
//                string folder = Path.Combine(_env.WebRootPath, "uploads", "tenants", tenant.Id.ToString());
//                if (!Directory.Exists(folder))
//                    Directory.CreateDirectory(folder);

//                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
//                newUploadedFilePath = Path.Combine(folder, fileName);

//                await using (var stream = new FileStream(newUploadedFilePath, FileMode.Create))
//                {
//                    await TenantDto.Image.CopyToAsync(stream);
//                }

//                // ثبت مسیر فایل قبلی جهت حذف پس از اطمینان از موفقیت تراکنش
//                if (!string.IsNullOrEmpty(tenant.ImagePath))
//                {
//                    oldFilePathToDelete = Path.Combine(_env.WebRootPath, tenant.ImagePath.TrimStart('/'));
//                }

//                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
//            }

//            await _db.SaveChangesAsync();
//            await transaction.CommitAsync();

//            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
//            _menuCache.Invalidate(tenant.Id.ToString());

//            // حذف عکس قدیمی فقط در صورتی که دیتابیس با موفقیت ثبت شد
//            if (oldFilePathToDelete != null && System.IO.File.Exists(oldFilePathToDelete))
//            {
//                System.IO.File.Delete(oldFilePathToDelete);
//            }

//            TempData["Success"] = "تغییرات با موفقیت ذخیره شد.";
//            return RedirectToPage("./Index");
//        }
//        catch
//        {
//            await transaction.RollbackAsync();

//            // در صورت ارور دیتابیس، فایل جدید آپلود شده پاک شود
//            if (newUploadedFilePath != null && System.IO.File.Exists(newUploadedFilePath))
//            {
//                System.IO.File.Delete(newUploadedFilePath);
//            }

//            throw;
//        }
//    }

//    private async Task LoadThemesAsync()
//    {
//        ThemeList = new SelectList(
//            await _db.Themes.Where(t => t.IsActive).AsNoTracking().ToListAsync(),
//            "Id",
//            "Name",
//            TenantDto.ThemeId
//        );
//    }

//    private static TenantEditDto MapToDto(Data.Entities.Tenant tenant)
//    {
//        return new TenantEditDto
//        {
//            Id = tenant.Id,
//            Name = tenant.Name,
//            Slug = tenant.Slug,
//            Subdomain = tenant.Subdomain,
//            CustomDomain = tenant.CustomDomain,
//            Website = tenant.WebSite,
//            Instagram = tenant.Instagram,
//            Telegram = tenant.Telegram,
//            WhatsApp = tenant.WhatsApp,
//            Phone = tenant.Phone,
//            Address = tenant.Address,
//            Description = tenant.Description,
//            ThemeId = tenant.ThemeId,
//            IsActive = tenant.IsActive,
//            WorkingTimesJson = tenant.WorkingTimesJson,
//            CurrentImage = tenant.ImagePath
//        };
//    }

//    private void UpdateEntity(Data.Entities.Tenant tenant)
//    {
//        tenant.Name = TenantDto.Name;
//        tenant.Slug = TenantDto.Slug;
//        tenant.Subdomain = TenantDto.Subdomain;
//        tenant.CustomDomain = TenantDto.CustomDomain;
//        tenant.WebSite = TenantDto.Website;
//        tenant.Instagram = TenantDto.Instagram;
//        tenant.Telegram = TenantDto.Telegram;
//        tenant.Phone = TenantDto.Phone;
//        tenant.Address = TenantDto.Address;
//        tenant.WhatsApp = TenantDto.WhatsApp;
//        tenant.WorkingTimesJson = TenantDto.WorkingTimesJson;
//        tenant.Description = TenantDto.Description;
//        tenant.IsActive = TenantDto.IsActive;
//        // ThemeId در خود متد OnPost مدیریت شد تا تغییرات تم بررسی شود
//    }
//}
