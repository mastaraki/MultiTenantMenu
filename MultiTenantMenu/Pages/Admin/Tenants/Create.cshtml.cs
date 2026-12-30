


using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Tanents;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly MenuImageStorageService _imageStorage;

    [BindProperty]
    public TenantCreateDto TenantDto { get; set; } = new();

    public SelectList ThemeList { get; set; } = null!;
    public SelectList PlanList { get; set; } = null!;

    public CreateModel(AppDbContext db, IWebHostEnvironment env, MenuImageStorageService imageStorage)
    {
        _db = db;
        _env = env;
        _imageStorage = imageStorage;
    }

    private async Task LoadLookupsAsync()
    {
        ThemeList = new SelectList(
            await _db.Themes.Where(t => t.IsActive).ToListAsync(), "Id", "Name");

        PlanList = new SelectList(
            await _db.Plans.OrderBy(p => p.Id).ToListAsync(), "Id", "Name",
            TenantDto.PlanId);
    }

    public async Task<IActionResult> OnGet()
    {
        // پیشفرض Bronze؛ اگر پلن دیگری با Id=1 باشد، در فرم قابل تغییر است
        var firstPlan = await _db.Plans.OrderBy(p => p.Id).Select(p => (int?)p.Id).FirstOrDefaultAsync();
        TenantDto.PlanId = firstPlan ?? 1;

        await LoadLookupsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadLookupsAsync();
            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
            return Page();
        }

        if (!await ValidateRouteValuesAsync())
        {
            await LoadLookupsAsync();
            TempData["Error"] = "یکی از آدرس‌ها قبلاً برای Tenant دیگری استفاده شده است.";
            return Page();
        }

        // اعتبارسنجی پلن
        var planExists = await _db.Plans.AnyAsync(p => p.Id == TenantDto.PlanId);
        if (!planExists)
        {
            ModelState.AddModelError("TenantDto.PlanId", "پلن انتخابشده معتبر نیست.");
            await LoadLookupsAsync();
            TempData["Error"] = "پلن انتخابشده معتبر نیست.";
            return Page();
        }

        // ۱) بررسی تم انتخابی و دریافت تنظیمات پیشفرض آن
        var theme = await _db.Themes
            .AsNoTracking()
            .Include(x => x.DefaultSetting)
            .FirstOrDefaultAsync(x => x.Id == TenantDto.ThemeId && x.IsActive);

        if (theme is null)
        {
            ModelState.AddModelError("TenantDto.ThemeId", "تم انتخابشده معتبر یا فعال نیست.");
            await LoadLookupsAsync();
            TempData["Error"] = "تم انتخابشده معتبر نیست.";
            return Page();
        }

        var defaultSetting = theme.DefaultSetting;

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

        // ۲) ساخت موجودیت تننت
        var tenant = new Data.Entities.Tenant
        {
            Name = TenantDto.Name,
            Subdomain = string.IsNullOrWhiteSpace(TenantDto.Subdomain)
                ? null
                : TenantRouteNormalizer.NormalizeSubdomain(TenantDto.Subdomain),
            CustomDomain = string.IsNullOrWhiteSpace(TenantDto.CustomDomain)
                ? null
                : TenantRouteNormalizer.NormalizeCustomDomain(TenantDto.CustomDomain),
            Slug = TenantRouteNormalizer.NormalizeSlug(TenantDto.Slug),
            Phone = TenantDto.Phone,
            Address = TenantDto.Address,
            Instagram = TenantDto.Instagram,
            Telegram = TenantDto.Telegram,
            WhatsApp = TenantDto.WhatsApp,
            WebSite = TenantDto.Website,
            Description = TenantDto.Description,
            IsActive = TenantDto.IsActive,
            ThemeId = TenantDto.ThemeId,
            PlanId = TenantDto.PlanId,
            WorkingTimesJson = TenantDto.WorkingTimesJson,

            // کپی مقادیر پیشفرض تم در تنظیمات این تننت
            ThemeSetting = new Data.Entities.TenantThemeSetting
            {
                PrimaryColor = defaultSetting?.PrimaryColor,
                SecondaryColor = defaultSetting?.SecondaryColor,
                GlassColor = defaultSetting?.GlassColor,
                PrimaryFontColor = defaultSetting?.PrimaryFontColor,
                SecondaryFontColor = defaultSetting?.SecondaryFontColor,
                BackgroundColor = defaultSetting?.BackgroundColor,
                CardColor = defaultSetting?.CardColor,
                FontFamily = defaultSetting?.FontFamily,
                BackgroundImage = defaultSetting?.BackgroundImage,
                DarkMode = defaultSetting?.DarkMode ?? theme.IsDark,
                CustomCss = defaultSetting?.CustomCss
            }
        };

        string? savedFilePath = null;

        // استفاده از تراکنش برای تضمین اینکه اگر آپلود یا ثبت ستینگ به خطا خورد، تننت ناقص ایجاد نشود
        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            // ۳) ثبت تننت و تنظیمات تم آن (EF Core هر دو را همزمان ثبت میکند و Id تننت مقدار میگیرد)
            _db.Tenants.Add(tenant);
            await _db.SaveChangesAsync();

            // ۴) ایجاد سه ردیف تنظیمات سفارش با مقادیر پیشفرض (غیرفعال)
            // این ردیفها در صفحه Edit تکمیل میشوند و Edit فرض میکند همیشه این سه ردیف وجود دارند.
            _db.TenantOrderSettings.AddRange(
                new Data.Entities.TenantOrderSetting
                {
                    TenantId = tenant.Id,
                    OrderType = Data.Entities.OrderType.DineIn,
                    IsEnabled = false,
                    PaymentMode = Data.Entities.PaymentMode.NoOnlinePayment,
                    RequirePhoneVerification = false,
                    TableMode = null
                },
                new Data.Entities.TenantOrderSetting
                {
                    TenantId = tenant.Id,
                    OrderType = Data.Entities.OrderType.Takeaway,
                    IsEnabled = false,
                    PaymentMode = Data.Entities.PaymentMode.NoOnlinePayment,
                    RequirePhoneVerification = false,
                    TableMode = null
                },
                new Data.Entities.TenantOrderSetting
                {
                    TenantId = tenant.Id,
                    OrderType = Data.Entities.OrderType.Delivery,
                    IsEnabled = false,
                    PaymentMode = Data.Entities.PaymentMode.NoOnlinePayment,
                    RequirePhoneVerification = false,
                    TableMode = null
                });

            await _db.SaveChangesAsync();

            // ۵) آپلود تصویر (در صورت ارسال)
            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
            {
                string folder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "tenants",
                    tenant.Id.ToString()
                );

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
                savedFilePath = Path.Combine(folder, fileName);

                await using (var stream = new FileStream(savedFilePath, FileMode.Create))
                {
                    await TenantDto.Image.CopyToAsync(stream);
                }

                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
                await _db.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            TempData["Success"] = "اطلاعات با موفقیت ثبت گردید.";
            return RedirectToPage("Index");
        }
        catch
        {
            await transaction.RollbackAsync();

            // در صورت بروز هر خطایی، اگر فایل آپلود شده باشد پاک میشود تا فایل هرز نماند
            if (savedFilePath != null && System.IO.File.Exists(savedFilePath))
            {
                System.IO.File.Delete(savedFilePath);
            }

            throw;
        }
    }

    private async Task<bool> ValidateRouteValuesAsync()
    {
        var isValid = true;

        var slug = TenantRouteNormalizer.NormalizeSlug(TenantDto.Slug);
        if (string.IsNullOrWhiteSpace(slug) || await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.Slug, slug))
        {
            ModelState.AddModelError("TenantDto.Slug", "این اسلاگ قبلاً استفاده شده است.");
            isValid = false;
        }

        var subdomain = string.IsNullOrWhiteSpace(TenantDto.Subdomain)
            ? null
            : TenantRouteNormalizer.NormalizeSubdomain(TenantDto.Subdomain);
        if (!string.IsNullOrWhiteSpace(subdomain) && await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.Subdomain, subdomain))
        {
            ModelState.AddModelError("TenantDto.Subdomain", "این ساب‌دامین قبلاً استفاده شده است.");
            isValid = false;
        }

        var customDomain = string.IsNullOrWhiteSpace(TenantDto.CustomDomain)
            ? null
            : TenantRouteNormalizer.NormalizeCustomDomain(TenantDto.CustomDomain);
        if (!string.IsNullOrWhiteSpace(customDomain) && await IsRouteTakenAsync(
                Data.Entities.TenantRouteType.CustomDomain, customDomain))
        {
            ModelState.AddModelError("TenantDto.CustomDomain", "این دامنه قبلاً استفاده شده است.");
            isValid = false;
        }

        return isValid;
    }

    private async Task<bool> IsRouteTakenAsync(
        Data.Entities.TenantRouteType routeType,
        string value)
    {
        var currentRouteTaken = routeType switch
        {
            Data.Entities.TenantRouteType.Slug => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Slug == value),
            Data.Entities.TenantRouteType.Subdomain => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Subdomain == value),
            Data.Entities.TenantRouteType.CustomDomain => await _db.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.CustomDomain == value),
            _ => false
        };

        if (currentRouteTaken)
            return true;

        return await _db.TenantRouteAliases.AnyAsync(a =>
            a.RouteType == routeType &&
            a.Value == value);
    }
}


//public class CreateModel : PageModel
//{
//    private readonly AppDbContext _db;
//    private readonly IWebHostEnvironment _env;

//    [BindProperty]
//    public TenantCreateDto TenantDto { get; set; } = new();

//   // public List<string> ThemeList { get; set; } = new();
//    public SelectList ThemeList { get; set; }

//    public CreateModel(AppDbContext db, IWebHostEnvironment env)
//    {
//        _db = db;
//        _env = env;
//    }

//    public async Task<IActionResult> OnGet()
//    {
//        //ThemeList = ThemeConstants.All;

//        ThemeList = new SelectList(await _db.Themes.Where(t => t.IsActive).ToListAsync(), "Id", "Name");
//        return Page();
//    }

//    public async Task<IActionResult> OnPostAsync()
//    {

//        if (!ModelState.IsValid)
//        {
//            TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";
//            return Page();
//        }

//        // ۱) بررسی تم انتخابی و دریافت تنظیمات پیش‌فرض آن
//        var theme = await _db.Themes
//            .AsNoTracking()
//            .Include(x => x.DefaultSetting)
//            .FirstOrDefaultAsync(x => x.Id == TenantDto.ThemeId && x.IsActive);

//        if (theme is null)
//        {
//            ModelState.AddModelError("TenantDto.ThemeId", "تم انتخاب‌شده معتبر یا فعال نیست.");
//            TempData["Error"] = "تم انتخاب‌شده معتبر نیست.";
//            return Page();
//        }

//        var defaultSetting = theme.DefaultSetting;


//        // 1) ابتدا Tenant را بسازیم تا Id بگیریم
//        var tenant = new Data.Entities.Tenant
//        {
//            Name = TenantDto.Name,
//            Subdomain = TenantDto.Subdomain,
//            CustomDomain = TenantDto.CustomDomain,
//            Slug = TenantDto.Slug,
//            Phone = TenantDto.Phone,
//            Address = TenantDto.Address,
//            Instagram = TenantDto.Instagram,
//            Telegram = TenantDto.Telegram,
//            WhatsApp = TenantDto.WhatsApp,
//            WebSite = TenantDto.Website,
//            Description = TenantDto.Description,
//            IsActive = TenantDto.IsActive,
//            ThemeId = TenantDto.ThemeId,
//            WorkingTimesJson = TenantDto.WorkingTimesJson,

//            // کپی مقادیر پیش‌فرض تم در تنظیمات این تننت
//            ThemeSetting = new Data.Entities.TenantThemeSetting
//            {
//                PrimaryColor = defaultSetting?.PrimaryColor,
//                SecondaryColor = defaultSetting?.SecondaryColor,
//                BackgroundColor = defaultSetting?.BackgroundColor,
//                CardColor = defaultSetting?.CardColor,
//                FontFamily = defaultSetting?.FontFamily,
//                BackgroundImage = defaultSetting?.BackgroundImage,
//                DarkMode = defaultSetting?.DarkMode ?? theme.IsDark,
//                CustomCss = defaultSetting?.CustomCss
//            }

//        };

//        string? savedFilePath = null;

//        // استفاده از تراکنش برای تضمین این‌که اگر آپلود یا ثبت ستینگ به خطا خورد، تننت ناقص ایجاد نشود
//        await using var transaction = await _db.Database.BeginTransactionAsync();

//        try
//        {
//            // ۳) ثبت تننت و تنظیمات تم آن (EF Core هر دو را هم‌زمان ثبت می‌کند و Id تننت مقدار می‌گیرد)
//            _db.Tenants.Add(tenant);
//            await _db.SaveChangesAsync();
//            // ۴) آپلود تصویر (در صورت ارسال)
//            if (TenantDto.Image != null && TenantDto.Image.Length > 0)
//            {
//                string folder = Path.Combine(
//                    _env.WebRootPath,
//                    "uploads",
//                    "tenants",
//                    tenant.Id.ToString()
//                );

//                if (!Directory.Exists(folder))
//                    Directory.CreateDirectory(folder);

//                string fileName = $"{Guid.NewGuid():N}{Path.GetExtension(TenantDto.Image.FileName)}";
//                savedFilePath = Path.Combine(folder, fileName);

//                await using (var stream = new FileStream(savedFilePath, FileMode.Create))
//                {
//                    await TenantDto.Image.CopyToAsync(stream);
//                }

//                tenant.ImagePath = $"/uploads/tenants/{tenant.Id}/{fileName}";
//                await _db.SaveChangesAsync();
//            }

//            await transaction.CommitAsync();

//            TempData["Success"] = "اطلاعات با موفقیت ثبت گردید.";
//            return RedirectToPage("Index");
//        }


//        catch
//        {
//            await transaction.RollbackAsync();

//            // در صورت بروز هر خطایی، اگر فایل آپلود شده باشد پاک می‌شود تا فایل هرز نماند
//            if (savedFilePath != null && System.IO.File.Exists(savedFilePath))
//            {
//                System.IO.File.Delete(savedFilePath);
//            }

//            throw;
//        }

//    }
//}
