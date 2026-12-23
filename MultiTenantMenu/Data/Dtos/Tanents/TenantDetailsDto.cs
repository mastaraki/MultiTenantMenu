namespace MultiTenantMenu.Data.Dtos.Tanents
{
    public class TenantDetailsDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;

        public string? CustomDomain { get; set; }
        public string? Subdomain { get; set; }

        public string Theme { get; set; } = string.Empty;

        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? Description { get; set; }
        public string? Website { get; set; }
        public string? Instagram { get; set; }
        public string? Telegram { get; set; }
        public string? WhatsApp { get; set; }

        public string? WorkingTimesJson { get; set; }

        public byte[]? QrCodeImage { get; set; }
        public string? ImagePath { get; set; }

        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }



}
