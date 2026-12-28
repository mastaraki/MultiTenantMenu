using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{

    public class Tenant
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        public string? Subdomain { get; set; }

        public string? CustomDomain { get; set; }

        [Required]
        public string Slug { get; set; }   // /menu/{slug}

        public int ThemeId { get; set; }

        public string? ImagePath { get; set; }

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? Instagram { get; set; }

        public string? Telegram { get; set; }

        public string? WhatsApp { get; set; }

        public string? WebSite { get; set; }

        public string? WorkingTimesJson { get; set; }

        public string? Description { get; set; }

        public string DefaultLanguage { get; set; } = "fa";

        // این کلید هویت ثابت QR است و به نام، اسلاگ، ساب‌دامین یا دامنه وابسته نیست.
        public Guid QrPublicKey { get; set; } = Guid.NewGuid();

        public byte[]? QrCodeImage { get; set; }

        public int PlanId { get; set; } = 1;          // جدید


        public bool IsActive { get; set; } = true;

        // Navigation

        public Theme Theme { get; set; } = null!;

        public TenantThemeSetting? ThemeSetting { get; set; }

        public List<MenuCategory> Categories { get; set; } = new();

        public List<MenuItem> Items { get; set; } = new();

        public List<TenantUser> TenantUsers { get; set; } = new();

        public List<MenuViewLog> MenuViewLogs { get; set; } = new();

        public List<TenantUsageStat> UsageStats { get; set; } = new ();

        public Plan Plan { get; set; } = null!;       // جدید

        public List<TenantOrderSetting> OrderSettings { get; set; } = new();

        public List<Order> Orders { get; set; } = new();


    }
}

