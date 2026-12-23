using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class Order
    {
        public int Id { get; set; }
        public int TenantId { get; set; }

        public OrderType OrderType { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.PendingConfirmation;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

        public int? TableNumber { get; set; }   // خالی = QR عمومی
        public int? DailyNumber { get; set; }   // شماره نوبت روزانه
        public DateTime OrderDate { get; set; } // تاریخ روز (بدون ساعت) برای یکتایی نوبت

        [MaxLength(100)] public string? CustomerName { get; set; }
        [MaxLength(11)] public string? CustomerPhone { get; set; }
        [MaxLength(500)] public string? CustomerAddress { get; set; }
        [MaxLength(500)] public string? Note { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public Tenant Tenant { get; set; } = null!;
        public List<OrderItem> Items { get; set; } = new();
    }

    public enum OrderStatus
    {
        PendingConfirmation = 0, // در انتظار تأیید رستوران
        Confirmed = 1,
        Preparing = 2,
        Ready = 3,
        Completed = 4,
        Cancelled = 5
    }

    public enum PaymentStatus
    {
        Unpaid = 0,
        Pending = 1,
        Paid = 2,
        Failed = 3,
        Refunded = 4
    }




    

}

