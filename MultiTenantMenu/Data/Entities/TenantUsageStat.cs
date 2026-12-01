namespace MultiTenantMenu.Data.Entities
{
    public class TenantUsageStat 
    {
        public int TenantId { get; set; }
        public DateOnly LogDate { get; set; } // تاریخ روز (برای تجمیع روزانه)
        public long RequestCount { get; set; }
        public long TotalBytesTransferred { get; set; } // ترافیک بر حسب بایت (ورودی + خروجی)
        public long TotalCpuTimeMs { get; set; }        // مجموع زمان پردازش بر حسب میلی‌ثانیه

        // Navigation Property
        public Tenant Tenant { get; set; } = null!;
    }
}
