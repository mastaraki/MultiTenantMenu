namespace MultiTenantMenu.Data.Entities
{

    public enum OrderType { DineIn = 1, Takeaway = 2, Delivery = 3 }
    public enum PaymentMode { NoOnlinePayment = 0, Optional = 1, Required = 2 }
    public enum TableMode { FromQr = 1, ManualEntry = 2, NoTable = 3 }

    public class TenantOrderSetting
    {
        public int Id { get; set; }
        public int TenantId { get; set; }

        public OrderType OrderType { get; set; }
        public bool IsEnabled { get; set; }
        public PaymentMode PaymentMode { get; set; }
        public bool RequirePhoneVerification { get; set; }
        public TableMode? TableMode { get; set; } // فقط برای DineIn

        public Tenant Tenant { get; set; } = null!;
    }

}
