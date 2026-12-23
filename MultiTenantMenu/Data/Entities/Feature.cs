using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class Feature
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string Key { get; set; } = string.Empty;   // برای کد

        [Required, MaxLength(100)]
        public string Title { get; set; } = string.Empty; // برای نمایش

        public bool IsBuiltIn { get; set; } // فیچر سیستمی، قابل حذف نیست
        public List<PlanFeature> PlanFeatures { get; set; } = new();
    }

    // به‌جای نوشتن دستی رشته‌ها در کد
    public static class FeatureKeys
    {
        public const string Ordering = "ordering";
        public const string PerTableQr = "per_table_qr";
        public const string OnlinePayment = "online_payment";
        public const string Takeaway = "takeaway";
        public const string Delivery = "delivery";

        // فیچرهایی که کد بهشون وابسته‌ست و نباید حذف بشن
        public static readonly string[] BuiltIn =
        {
        Ordering, PerTableQr, OnlinePayment, Takeaway, Delivery
    };
    }
}

