using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.ViewModels
{
    public class MenuPageViewModel
    {
        public Data.Entities.Tenant Tenant { get; set; } = null!;
        public Theme Theme { get; set; } = null!;
        public TenantThemeSetting? ThemeSetting { get; set; }

        public List<MenuCategory> Categories { get; set; } = new();
        public List<MenuItem> Items { get; set; } = new();
    }
}
