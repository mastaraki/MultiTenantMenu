using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{

    public class Order
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public Guid PublicToken { get; set; } = Guid.NewGuid(); // برای لینک پیگیری

        public OrderType OrderType { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.NotRequired;
        public PaymentMethodType? PaymentMethod { get; set; }

        [MaxLength(30)]
        public string? PaymentReference { get; set; }  // شماره پیگیری واریز

        public DateOnly OrderDate { get; set; }
        public int DailyNumber { get; set; }
        public int? TableNumber { get; set; }

        [MaxLength(100)] public string? CustomerName { get; set; }
        [MaxLength(15)] public string? CustomerPhone { get; set; }
        [MaxLength(500)] public string? Address { get; set; }
        [MaxLength(500)] public string? Note { get; set; }

        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string? PaymentAuthority { get; set; }  // شناسه تراکنش درگاه
        public Tenant Tenant { get; set; } = null!;
        public List<OrderItem> Items { get; set; } = new();
    }



    public enum OrderStatus { Pending = 1, Confirmed = 2, Preparing = 3, Ready = 4, Completed = 5, Cancelled = 6 }
    public enum PaymentStatus
    {
        NotRequired = 0,
        Pending = 1,
        Paid = 2,
        Failed = 3,
        AwaitingConfirmation = 4   // کارت‌به‌کارت، منتظر تأیید رستوران

    }


}