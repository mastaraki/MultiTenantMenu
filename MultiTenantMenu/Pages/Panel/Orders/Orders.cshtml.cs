using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Panel.Orders;

public class OrdersModel : PageModel
{
    private readonly AppDbContext _db;
    public OrdersModel(AppDbContext db) => _db = db;

    public List<Order> Orders { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddMinutes(210));

        Orders = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.OrderDate == today &&
                        o.Status != OrderStatus.Cancelled &&
                        o.PaymentStatus != PaymentStatus.Pending)
            .OrderByDescending(o => o.DailyNumber)
            .ToListAsync();
    }

    public static int Tab(OrderStatus s) => s switch
    {
        OrderStatus.Preparing => 1,
        OrderStatus.Ready => 2,
        OrderStatus.Completed => 3,
        _ => 0
    };

    public static OrderStatus? Next(OrderStatus s) => s switch
    {
        OrderStatus.Pending or OrderStatus.Confirmed => OrderStatus.Preparing,
        OrderStatus.Preparing => OrderStatus.Ready,
        OrderStatus.Ready => OrderStatus.Completed,
        _ => null
    };

    public async Task<IActionResult> OnPostStatusAsync(int id, OrderStatus status)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        bool allowed = status == Next(order.Status) ||
            status == OrderStatus.Cancelled && order.Status < OrderStatus.Ready;

        if (!allowed) return BadRequest();

        order.Status = status;
        await _db.SaveChangesAsync();
        return new OkResult();
    }

    // دکمه «واریز را دیدم، تأیید» این متد را صدا می‌زند
    public async Task<IActionResult> OnPostConfirmPaymentAsync(int id)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order?.PaymentStatus != PaymentStatus.AwaitingConfirmation)
            return BadRequest();

        order.PaymentStatus = PaymentStatus.Paid;
        await _db.SaveChangesAsync();
        return new OkResult();
    }

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();
        return Redirect("/panel/login");
    }
}