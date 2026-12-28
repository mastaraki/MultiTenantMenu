namespace MultiTenantMenu.Data.Dtos.Tanents
{
    public class TenantDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Subdomain { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? CustomDomain { get; set; }
        public string MenuUrl { get; set; } = string.Empty;
        public string Theme { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string? ImagePath  { get; set; }
        public bool HasQrCode { get; set; } // برای کنترل دکمه نمایش/ساخت QR
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;

    }



}
