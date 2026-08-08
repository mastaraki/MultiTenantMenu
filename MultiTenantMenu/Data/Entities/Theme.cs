namespace MultiTenantMenu.Data.Entities
{
    public class Theme
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string CssFile { get; set; }

        public bool IsDark { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation

        public List<Tenant> Tenants { get; set; } = new();
    }
    }

