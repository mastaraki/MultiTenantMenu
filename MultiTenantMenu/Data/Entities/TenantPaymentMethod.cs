using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class TenantPaymentMethod
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public PaymentMethodType Method { get; set; }
        public bool IsEnabled { get; set; }

        [MaxLength(36)] public string? MerchantId { get; set; }  // درگاه
        [MaxLength(16)] public string? CardNumber { get; set; }  // کارت‌به‌کارت
        [MaxLength(100)] public string? CardHolder { get; set; }

        public Tenant Tenant { get; set; } = null!;
    }

    public enum PaymentMethodType { Zarinpal = 1, CardToCard = 2 }

}