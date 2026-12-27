using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Services;

public class PaymentService
{
    private readonly AppDbContext _db;
    private readonly IPaymentGateway _gateway;

    public PaymentService(AppDbContext db, IPaymentGateway gateway)
    {
        _db = db;
        _gateway = gateway;
    }

    private Task<Order?> FindAsync(int tenantId, Guid token) =>
        _db.Orders.IgnoreQueryFilters()
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.PublicToken == token);

    // کد پذیرنده همان رستوران
    private Task<string?> MerchantAsync(int tenantId) =>
        _db.TenantPaymentMethods.IgnoreQueryFilters()
            .Where(m => m.TenantId == tenantId && m.IsEnabled &&
                        m.Method == PaymentMethodType.Zarinpal)
            .Select(m => m.MerchantId)
            .FirstOrDefaultAsync();

    // آدرس درگاه را برمی‌گرداند؛ null یعنی شروع پرداخت ناموفق بود
    public async Task<string?> StartAsync(int tenantId, Guid token, string callbackUrl)
    {
        var order = await FindAsync(tenantId, token);
        if (order?.PaymentStatus != PaymentStatus.Pending) return null;

        var merchant = await MerchantAsync(tenantId);
        var start = merchant == null ? null : await _gateway.RequestAsync(
            merchant, (long)Math.Round(order.TotalAmount), callbackUrl,
            $"سفارش {order.DailyNumber}", order.CustomerPhone);

        if (start == null)
            order.PaymentStatus = PaymentStatus.Failed;
        else
            order.PaymentAuthority = start.Authority;

        await _db.SaveChangesAsync();
        return start?.RedirectUrl;
    }

    // بعد از بازگشت از درگاه؛ فقط Verify موفق سفارش را Paid می‌کند
    public async Task<Order?> CompleteAsync(int tenantId, Guid token, string? authority, string? status)
    {
        var order = await FindAsync(tenantId, token);
        if (order == null || order.PaymentAuthority == null ||
            order.PaymentAuthority != authority)
            return null;

        if (order.PaymentStatus == PaymentStatus.Paid) return order; // رفرش صفحه

        var merchant = await MerchantAsync(tenantId);
        var refId = status == "OK" && merchant != null
            ? await _gateway.VerifyAsync(merchant, (long)Math.Round(order.TotalAmount), authority)
            : null;

        order.PaymentStatus = refId != null ? PaymentStatus.Paid : PaymentStatus.Failed;
        order.PaymentReference = refId;
        await _db.SaveChangesAsync();
        return order;
    }
}
