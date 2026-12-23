using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Dtos.Tanents
{
    public class TenantOrderSettingDto
    {
        public OrderType OrderType { get; set; }
        public bool IsEnabled { get; set; }
        public PaymentMode PaymentMode { get; set; }
        public bool RequirePhoneVerification { get; set; }
        public TableMode? TableMode { get; set; }
    }


}
