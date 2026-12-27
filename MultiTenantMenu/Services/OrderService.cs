using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Services;

public record CartLine(int MenuItemId, int Quantity);

public record OrderRequest(OrderType Type, List<CartLine> Lines, PaymentMethodType? Method,
    int? TableNumber, string? Name, string? Phone, string? Address, string? Note,
    string? PaymentReference);

public record PaymentChoice(PaymentMethodType Type, string? CardNumber, string? CardHolder);

public record OrderResult(Order? Order, string? Error);

public record OrderOption(OrderType Type, TableMode? TableMode, PaymentMode Payment, bool Verify);

public class OrderService
{
    private readonly AppDbContext _db;
    private readonly FeatureService _features;

    public OrderService(AppDbContext db, FeatureService features)
    {
        _db = db;
        _features = features;
    }

    // آیا پلن تننت این نوع سفارش را دارد؟
    private static bool PlanAllows(HashSet<string> f, OrderType type) =>
        f.Contains(FeatureKeys.Ordering) && type switch
        {
            OrderType.DineIn => true,
            OrderType.Takeaway => f.Contains(FeatureKeys.Takeaway),
            OrderType.Delivery => f.Contains(FeatureKeys.Delivery),
            _ => false
        };

    // گزینه‌هایی که در منو به مشتری نمایش داده می‌شود
    public async Task<List<OrderOption>> GetOptionsAsync(int tenantId)
    {
        var f = await _features.GetTenantFeaturesAsync(tenantId);

        var settings = await _db.TenantOrderSettings.IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.IsEnabled)
            .OrderBy(s => s.OrderType)
            .ToListAsync();

        return settings
            .Where(s => PlanAllows(f, s.OrderType))
            .Select(s => new OrderOption(
                s.OrderType,
                s.TableMode == TableMode.FromQr && !f.Contains(FeatureKeys.PerTableQr)
                    ? TableMode.ManualEntry
                    : s.TableMode,
                f.Contains(FeatureKeys.OnlinePayment) ? s.PaymentMode : PaymentMode.NoOnlinePayment,
                s.OrderType != OrderType.DineIn && s.RequirePhoneVerification))
            .ToList();
    }

    // روش‌هایی که ادمین برای این رستوران روشن کرده است
    public async Task<List<PaymentChoice>> GetPaymentMethodsAsync(int tenantId)
    {
        var f = await _features.GetTenantFeaturesAsync(tenantId);
        if (!f.Contains(FeatureKeys.OnlinePayment)) return new();

        return await _db.TenantPaymentMethods.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsEnabled)
            .OrderBy(x => x.Method)
            .Select(x => new PaymentChoice(x.Method, x.CardNumber, x.CardHolder))
            .ToListAsync();
    }

    public async Task<OrderResult> CreateAsync(int tenantId, OrderRequest r, string? verifiedPhone)
    {
        static OrderResult Fail(string m) => new(null, m);

        // ۱) پلن و تنظیمات
        var features = await _features.GetTenantFeaturesAsync(tenantId);
        var setting = await _db.TenantOrderSettings.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.OrderType == r.Type);

        if (!PlanAllows(features, r.Type) || setting is not { IsEnabled: true })
            return Fail("این نوع سفارش فعال نیست.");

        // ۲) اطلاعات مشتری
        // سر میز شماره لازم ندارد؛ بقیه با فرمت یکسان 09xxxxxxxxx
        var phone = r.Type == OrderType.DineIn ? null : OtpService.Normalize(r.Phone);
        var address = r.Address?.Trim();

        if (r.Type != OrderType.DineIn && string.IsNullOrEmpty(phone))
            return Fail("شماره موبایل معتبر لازم است.");
        if (r.Type != OrderType.DineIn && setting.RequirePhoneVerification && phone != verifiedPhone)
            return Fail("ابتدا شماره موبایل را تأیید کنید.");
        if (r.Type == OrderType.Delivery && string.IsNullOrEmpty(address))
            return Fail("آدرس لازم است.");
        if (phone?.Length > 15 || address?.Length > 500 ||
            r.Name?.Length > 100 || r.Note?.Length > 500)
            return Fail("طول یکی از فیلدها زیاد است.");

        int? table = null;
        if (r.Type == OrderType.DineIn && setting.TableMode != TableMode.NoTable)
        {
            if (r.TableNumber is null or < 0) return Fail("شماره میز لازم است.");
            table = r.TableNumber > 0 ? r.TableNumber : null; // صفر = عمومی
        }

        // ۳) سبد خرید؛ قیمت فقط از دیتابیس
        if (r.Lines is not { Count: > 0 and <= 50 } ||
            r.Lines.Any(l => l.Quantity is < 1 or > 50))
            return Fail("سبد خرید معتبر نیست.");

        var quantities = r.Lines.GroupBy(l => l.MenuItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));
        var ids = quantities.Keys.ToList();

        var items = await _db.MenuItems
            .IgnoreQueryFilters() // تننت را پایین صریح فیلتر می‌کنیم
            .AsNoTracking()
            .Where(i => ids.Contains(i.Id) && i.TenantId == tenantId &&
                        i.IsActive && i.IsAvalable && i.MenuCategory.IsActive)
            .ToListAsync();

        if (items.Count != ids.Count)
            return Fail("بعضی از آیتم‌ها دیگر موجود نیستند.");

        // ۴) پرداخت
        var mode = features.Contains(FeatureKeys.OnlinePayment)
            ? setting.PaymentMode
            : PaymentMode.NoOnlinePayment;

        var methods = mode == PaymentMode.NoOnlinePayment
            ? new List<PaymentChoice>()
            : await GetPaymentMethodsAsync(tenantId);

        PaymentMethodType? method = null;
        string? reference = null;
        var paymentStatus = PaymentStatus.NotRequired;

        if (methods.Count > 0)
        {
            if (r.Method == null)
            {
                if (mode == PaymentMode.Required) return Fail("روش پرداخت را انتخاب کنید.");
            }
            else
            {
                if (!methods.Any(m => m.Type == r.Method)) return Fail("این روش پرداخت فعال نیست.");
                method = r.Method;

                if (method == PaymentMethodType.CardToCard)
                {
                    reference = r.PaymentReference?.Trim();
                    if (reference is not { Length: >= 4 and <= 30 } || !reference.All(char.IsDigit))
                        return Fail("شماره پیگیری واریز را وارد کنید.");
                    paymentStatus = PaymentStatus.AwaitingConfirmation;
                }
                else
                    paymentStatus = PaymentStatus.Pending; // تا پرداخت موفق در درگاه
            }
        }

        // ۵) ساخت و ذخیره
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(210)); // ایران

        var order = new Order
        {
            TenantId = tenantId,
            OrderType = r.Type,
            PaymentStatus = paymentStatus,
            PaymentMethod = method,
            PaymentReference = reference,
            OrderDate = today,
            TableNumber = table,
            CustomerName = r.Name?.Trim(),
            CustomerPhone = phone,
            Address = r.Type == OrderType.Delivery ? address : null,
            Note = r.Note?.Trim(),
            TotalAmount = items.Sum(i => i.Price * quantities[i.Id]),
            Items = items.Select(i => new OrderItem
            {
                MenuItemId = i.Id,
                ItemName = i.Name,
                UnitPrice = i.Price,
                Quantity = quantities[i.Id]
            }).ToList()
        };

        _db.Orders.Add(order);

        for (int attempt = 1; ; attempt++)
        {
            order.DailyNumber = 1 + (await _db.Orders.IgnoreQueryFilters()
                .Where(o => o.TenantId == tenantId && o.OrderDate == today)
                .MaxAsync(o => (int?)o.DailyNumber) ?? 0);
            try
            {
                await _db.SaveChangesAsync();
                return new(order, null);
            }
            catch (DbUpdateException) when (attempt < 3) { } // شماره تکراری
        }
    }
}