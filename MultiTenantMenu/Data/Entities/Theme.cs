namespace MultiTenantMenu.Data.Entities
{
    public class Theme
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public bool IsDark { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation
        public ThemeDefaultSetting DefaultSetting { get; set; } = null!;

        public List<Tenant> Tenants { get; set; } = new();
    }
    }

