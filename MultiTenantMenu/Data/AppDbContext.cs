using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Data
{
    public class AppDbContext : DbContext
    {
        private readonly TenantContext _tenant;

        public AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant)
            : base(options)
        {
            _tenant = tenant;
        }

        // اگر تننتی در کار نباشد صفر برمی‌گردد و هیچ ردیفی پیدا نمی‌شود
        public int CurrentTenantId => _tenant.CurrentTenant?.Id ?? 0;

        public DbSet<Entities.Tenant> Tenants { get; set; }
        public DbSet<TenantRouteAlias> TenantRouteAliases { get; set; }
        public DbSet<TenantUser> TenantUsers { get; set; }
        public DbSet<Customer> Customers { get; set; }

        public DbSet<TenantThemeSetting> TenantThemeSettings { get; set; }
        public DbSet<TenantUsageStat> TenantUsageStats { get; set; }
        public DbSet<TenantOrderSetting> TenantOrderSettings { get; set; }

        public DbSet<MenuCategory> MenuCategories { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<MenuItemIngredient> MenuItemIngredients { get; set; }
        public DbSet<MenuViewLog> MenuViewLogs { get; set; }

        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<Plan> Plans { get; set; }
        public DbSet<Feature> Features { get; set; }
        public DbSet<PlanFeature> PlanFeatures { get; set; }

        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<Theme> Themes { get; set; }
        public DbSet<ThemeDefaultSetting> ThemeDefaultSettings { get; set; }

        public DbSet<TenantPaymentMethod> TenantPaymentMethods { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // همه‌ی جدول‌های این DbContext باید در schema استاندارد SQL Server باشند.
            // این مقدار پایه است و نگاشت‌های صریح پایین از تغییر ناخواسته‌ی schema
            // در Configurationهای آینده جلوگیری می‌کنند.
            modelBuilder.HasDefaultSchema("dbo");

            // تنظیمات جدول‌ها از کلاس‌های Configuration
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            ConfigureDboTables(modelBuilder);

            // فیلترهای جداسازی تننت‌ها
            ApplyQueryFilters(modelBuilder);
        }

        private static void ConfigureDboTables(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Entities.Tenant>().ToTable("Tenants", "dbo");
            modelBuilder.Entity<TenantRouteAlias>().ToTable("TenantRouteAliases", "dbo");
            modelBuilder.Entity<TenantUser>().ToTable("TenantUsers", "dbo");
            modelBuilder.Entity<Customer>().ToTable("Customers", "dbo");
            modelBuilder.Entity<TenantThemeSetting>().ToTable("TenantThemeSettings", "dbo");
            modelBuilder.Entity<TenantUsageStat>().ToTable("TenantUsageStats", "dbo");
            modelBuilder.Entity<TenantOrderSetting>().ToTable("TenantOrderSettings", "dbo");

            modelBuilder.Entity<MenuCategory>().ToTable("MenuCategories", "dbo");
            modelBuilder.Entity<MenuItem>().ToTable("MenuItems", "dbo");
            modelBuilder.Entity<Ingredient>().ToTable("Ingredients", "dbo");
            modelBuilder.Entity<MenuItemIngredient>().ToTable("MenuItemIngredients", "dbo");
            modelBuilder.Entity<MenuViewLog>().ToTable("MenuViewLogs", "dbo");

            modelBuilder.Entity<Order>().ToTable("Orders", "dbo");
            modelBuilder.Entity<OrderItem>().ToTable("OrderItems", "dbo");

            modelBuilder.Entity<Plan>().ToTable("Plans", "dbo");
            modelBuilder.Entity<Feature>().ToTable("Features", "dbo");
            modelBuilder.Entity<PlanFeature>().ToTable("PlanFeatures", "dbo");

            modelBuilder.Entity<AdminUser>().ToTable("AdminUsers", "dbo");
            modelBuilder.Entity<Theme>().ToTable("Themes", "dbo");
            modelBuilder.Entity<ThemeDefaultSetting>().ToTable("ThemeDefaultSettings", "dbo");
            modelBuilder.Entity<TenantPaymentMethod>().ToTable("TenantPaymentMethods", "dbo");
        }

        private void ApplyQueryFilters(ModelBuilder m)
        {
            m.Entity<TenantUser>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
            m.Entity<TenantOrderSetting>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

            m.Entity<MenuCategory>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
            m.Entity<MenuItem>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
            m.Entity<Ingredient>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
            m.Entity<MenuItemIngredient>().HasQueryFilter(x => x.MenuItem.TenantId == CurrentTenantId);
            m.Entity<MenuViewLog>().HasQueryFilter(x => x.TenantId == CurrentTenantId);

            m.Entity<Order>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
            m.Entity<OrderItem>().HasQueryFilter(x => x.Order.TenantId == CurrentTenantId);
            m.Entity<TenantPaymentMethod>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        }
    }
}
