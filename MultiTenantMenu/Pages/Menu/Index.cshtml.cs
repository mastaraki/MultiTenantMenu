using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;
using MultiTenantMenu.ViewModels;

namespace MultiTenantMenu.Pages.Menu;

public class IndexModel : PageModel
{
    private const string VerifiedKey = "VerifiedPhone";

    private readonly AppDbContext _db;
    private readonly TenantMenuCache _menuCache;
    private readonly OrderService _orders;
    private readonly OtpService _otp;
    private readonly IMemoryCache _cache;

    public IndexModel(AppDbContext db, TenantMenuCache menuCache, OrderService orders,
        OtpService otp, IMemoryCache cache)
    {
        _db = db;
        _menuCache = menuCache;
        _orders = orders;
        _otp = otp;
        _cache = cache;
    }

    public Data.Entities.Tenant? Tenant { get; private set; }
    public List<MenuCategory> Categories { get; private set; } = new();
    public MenuPageViewModel ViewModel { get; private set; } = new();

    public record PhoneRequest(string? Phone, string? Code);

    private class Counter { public int Count; }

    private Data.Entities.Tenant? CurrentTenant =>
        HttpContext.Items["Tenant"] as Data.Entities.Tenant;

    public async Task OnGet(string? slug)
    {
        if (CurrentTenant is not { Id: var tenantId })
            return;

        var key = tenantId.ToString();

        ViewData["OrderOptions"] = await _menuCache.GetOrCreateAsync(
            key, "order-options", () => _orders.GetOptionsAsync(tenantId));
        ViewData["PaymentMethods"] = await _menuCache.GetOrCreateAsync(
            key, "payment-methods", () => _orders.GetPaymentMethodsAsync(tenantId));
        ViewData[VerifiedKey] = HttpContext.Session.GetString(VerifiedKey);

        var vm = await _menuCache.GetOrCreateAsync(
            key, "menu-vm", () => BuildViewModelAsync(tenantId));

        if (vm == null)
            return;

        ViewModel = vm;
        Tenant = vm.Tenant;
        Categories = vm.Categories;
    }

    public async Task<IActionResult> OnPostSendCodeAsync([FromBody] PhoneRequest? request)
    {
        if (CurrentTenant is not { } tenant) return NotFound();

        var phone = OtpService.Normalize(request?.Phone);
        if (phone == null) return Error("شماره موبایل معتبر نیست.");

        // فقط وقتی رستوران تأیید موبایل خواسته، پیامک ارسال می‌شود
        var options = await _orders.GetOptionsAsync(tenant.Id);
        if (!options.Any(o => o.Verify)) return Error("تأیید موبایل فعال نیست.");

        // محدودیت هر IP تا کسی با شماره‌های مختلف هزینه پیامک نسازد
        var counter = _cache.GetOrCreate($"otp-ip:{HttpContext.Connection.RemoteIpAddress}", e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return new Counter();
        })!;
        if (Interlocked.Increment(ref counter.Count) > 20)
            return Error("تعداد درخواست زیاد است. بعداً تلاش کنید.");

        if (await _otp.SendAsync("order", phone) is { } error)
            return Error(error);

        SmsSender.DevCodes.TryGetValue(phone, out var devCode); // فقط در توسعه پر می‌شود
        return new JsonResult(new { devCode });
    }

    public IActionResult OnPostVerifyCode([FromBody] PhoneRequest? request)
    {
        var phone = OtpService.Normalize(request?.Phone);

        if (phone == null || !_otp.Verify("order", phone, request!.Code))
            return Error("کد اشتباه یا منقضی شده است.");

        HttpContext.Session.SetString(VerifiedKey, phone);
        return new JsonResult(new { phone });
    }

    public async Task<IActionResult> OnPostOrderAsync([FromBody] OrderRequest? request)
    {
        if (CurrentTenant is not { } tenant) return NotFound();
        if (request == null) return Error("اطلاعات سفارش معتبر نیست.");

        var result = await _orders.CreateAsync(
            tenant.Id, request, HttpContext.Session.GetString(VerifiedKey));

        if (result.Order is not { } order)
            return Error(result.Error!);

        return new JsonResult(new
        {
            number = order.DailyNumber,
            total = order.TotalAmount,
            paymentPending = order.PaymentStatus == PaymentStatus.Pending,
            paymentReview = order.PaymentStatus == PaymentStatus.AwaitingConfirmation
        });
    }

    private BadRequestObjectResult Error(string message) => BadRequest(new { error = message });

    private async Task<MenuPageViewModel?> BuildViewModelAsync(int tenantId)
    {
        var tenant = await _db.Tenants
            .AsNoTracking()
            .Include(t => t.Theme)
            .Include(t => t.ThemeSetting)
            .FirstOrDefaultAsync(t => t.Id == tenantId);

        if (tenant == null)
            return null;

        tenant.QrCodeImage = null;

        var allCategories = await _db.MenuCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();

        var allItems = await _db.MenuItems
            .IgnoreQueryFilters()
            .AsNoTrackingWithIdentityResolution()
            .Where(i => i.TenantId == tenantId && i.IsActive)
            .OrderBy(i => i.SortOrder)
            .Include(i => i.MenuItemIngredients)
                .ThenInclude(mi => mi.Ingredient)
            .AsSplitQuery()
            .ToListAsync();

        var itemsByCategory = allItems.ToLookup(i => i.MenuCategoryId);
        var childrenByParent = allCategories.ToLookup(c => c.ParentId);
        var visibleItems = new List<MenuItem>();

        void Fill(MenuCategory category)
        {
            category.Items = itemsByCategory[category.Id].ToList();
            category.Children = childrenByParent[category.Id].ToList();
            visibleItems.AddRange(category.Items);

            foreach (var child in category.Children)
                Fill(child);
        }

        var roots = childrenByParent[null].ToList();
        roots.ForEach(Fill);

        return new MenuPageViewModel
        {
            Tenant = tenant,
            Theme = tenant.Theme,
            ThemeSetting = tenant.ThemeSetting,
            Categories = roots,
            Items = visibleItems
        };
    }
}