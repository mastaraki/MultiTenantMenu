using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Helpers;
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

        public DbSet<Entities.Tenant> Tenants { get; set; }
        public DbSet<MenuCategory> MenuCategories { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<TenantUser> TenantUsers { get; set; }
        public DbSet<ThemeDefaultSetting> ThemeDefaultSettings { get; set; }
        public DbSet<MenuViewLog> MenuViewLogs { get; set; }
        public DbSet<Theme> Themes { get; set; }
        public DbSet<TenantThemeSetting> TenantThemeSettings { get; set; }
        public DbSet<TenantUsageStat> TenantUsageStats { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<MenuItemIngredient> MenuItemIngredients { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<Plan> Plans { get; set; }
        public DbSet<Feature> Features { get; set; }
        public DbSet<PlanFeature> PlanFeatures { get; set; }
        public DbSet<TenantOrderSetting> TenantOrderSettings { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.Entity<Entities.Tenant>()
                    .HasOne(t => t.Theme)
                    .WithMany(t => t.Tenants)
                    .HasForeignKey(t => t.ThemeId)
                    .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Entities.Tenant>()
                .HasOne(t => t.ThemeSetting)
                .WithOne(s => s.Tenant)
                .HasForeignKey<TenantThemeSetting>(s => s.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Entities.Tenant>()
                .HasOne(t => t.Plan)
                .WithMany(p => p.Tenants)
                .HasForeignKey(t => t.PlanId)
                .OnDelete(DeleteBehavior.Restrict);

                        modelBuilder.Entity<Entities.Tenant>()
                            .Property(t => t.PlanId)
                            .HasDefaultValue(1);

            modelBuilder.Entity<TenantOrderSetting>(e =>
            {
                e.HasOne(s => s.Tenant)
                    .WithMany(t => t.OrderSettings)
                    .HasForeignKey(s => s.TenantId)
                    .OnDelete(DeleteBehavior.Cascade); // با حذف تننت پاک بشه

                // هر تننت برای هر نوع سفارش فقط یک تنظیم
                e.HasIndex(s => new { s.TenantId, s.OrderType }).IsUnique();

                // هر رستوران فقط تنظیمات خودش رو ببینه
                e.HasQueryFilter(s =>
                    _tenant.CurrentTenant != null &&
                    s.TenantId == _tenant.CurrentTenant.Id);
            });

            modelBuilder.Entity<PlanFeature>()
                .HasKey(pf => new { pf.PlanId, pf.FeatureId }); // تکراری ثبت نشه

            modelBuilder.Entity<Feature>()
                .HasIndex(f => f.Key)
                .IsUnique();

            modelBuilder.Entity<Plan>().HasData(
                new Plan { Id = 1, Name = "Bronze" },
                new Plan { Id = 2, Name = "Silver" },
                new Plan { Id = 3, Name = "Gold" });

            modelBuilder.Entity<Feature>().HasData(
                     new Feature { Id = 1, Key = FeatureKeys.Ordering, Title = "ثبت سفارش", IsBuiltIn = true },
                     new Feature { Id = 2, Key = FeatureKeys.PerTableQr, Title = "QR اختصاصی میز", IsBuiltIn = true },
                     new Feature { Id = 3, Key = FeatureKeys.OnlinePayment, Title = "پرداخت آنلاین", IsBuiltIn = true }
                 );

            modelBuilder.Entity<PlanFeature>().HasData(
                // برنزی
                new PlanFeature { PlanId = 1, FeatureId = 1 },
                // نقره‌ای
                new PlanFeature { PlanId = 2, FeatureId = 1 },
                new PlanFeature { PlanId = 2, FeatureId = 2 },
                // طلایی
                new PlanFeature { PlanId = 3, FeatureId = 1 },
                new PlanFeature { PlanId = 3, FeatureId = 2 },
                new PlanFeature { PlanId = 3, FeatureId = 3 });

            modelBuilder.Entity<Theme>()
                   .HasOne(x => x.DefaultSetting)
                   .WithOne(x => x.Theme)
                   .HasForeignKey<ThemeDefaultSetting>(x => x.ThemeId)
                   .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Entities.Tenant>()
               .HasOne(x => x.Theme)
               .WithMany(x => x.Tenants)
               .HasForeignKey(x => x.ThemeId)
               .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TenantThemeSetting>()
                    .HasIndex(x => x.TenantId)
                    .IsUnique();


            // Category self reference
            modelBuilder.Entity<MenuCategory>()
                    .HasOne(c => c.Parent)
                    .WithMany(c => c.Children)
                    .HasForeignKey(c => c.ParentId)
                    .OnDelete(DeleteBehavior.Restrict);


            // Category -> Tenant
            modelBuilder.Entity<MenuCategory>()
                .HasOne(c => c.Tenant)
                .WithMany(t => t.Categories)
                .HasForeignKey(c => c.TenantId)
                .OnDelete(DeleteBehavior.NoAction);

            // Item -> Category
            modelBuilder.Entity<MenuItem>()
                .HasOne(i => i.MenuCategory)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.MenuCategoryId)
                .OnDelete(DeleteBehavior.NoAction);

            // Item -> Tenant
            modelBuilder.Entity<MenuItem>()
                .HasOne(i => i.Tenant)
                .WithMany(t => t.Items)
                .HasForeignKey(i => i.TenantId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TenantUser>()
                .HasOne(t => t.Tenant)
                .WithMany(x => x.TenantUsers)
                .HasForeignKey(t => t.TenantId);


            modelBuilder.Entity<MenuViewLog>()
                .HasQueryFilter(v =>
                    _tenant.CurrentTenant != null &&
                    v.TenantId == _tenant.CurrentTenant.Id);

            modelBuilder.Entity<TenantUser>()
                .HasQueryFilter(v =>
                    _tenant.CurrentTenant != null &&
                    v.TenantId == _tenant.CurrentTenant.Id);


           


            modelBuilder.Entity<TenantUsageStat>(entity =>
            {
                entity.ToTable("TenantUsageStats", "dbo"); // تعیین دقیق اسکیما به عنوان dbo

                entity.HasKey(s => s.TenantId);

                entity.HasOne(s => s.Tenant)
                      .WithMany(t => t.UsageStats) // به EF Core می‌گوید همین رابطه مدنظر است
                      .HasForeignKey(s => s.TenantId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(s => new { s.TenantId, s.LogDate }).IsUnique();
            });

            modelBuilder.Entity<Ingredient>()
            .HasOne(i => i.Tenant)

            .WithMany() // یا اگر در Tenant کالکشن Ingredients گذاشتید: .WithMany(t => t.Ingredients)
            .HasForeignKey(i => i.TenantId)

            .OnDelete(DeleteBehavior.Cascade); // در صورت حذف یک تننت، مواد اولیه‌اش هم پاک شود
            
                // ۱. تعریف کلید ترکیبی برای جدول واسط
            modelBuilder.Entity<MenuItemIngredient>()
                .HasKey(mi => new { mi.MenuItemId, mi.IngredientId });

            // ۲. ارتباط با MenuItem
            modelBuilder.Entity<MenuItemIngredient>()
                .HasOne(mi => mi.MenuItem)
                .WithMany(m => m.MenuItemIngredients)
                .HasForeignKey(mi => mi.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade); // در صورت حذف آیتم منو، رکوردهای واسط آن هم پاک شوند

            // ۳. ارتباط با Ingredient
            modelBuilder.Entity<MenuItemIngredient>()
                .HasOne(mi => mi.Ingredient)
                .WithMany(i => i.MenuItemIngredients)
                .HasForeignKey(mi => mi.IngredientId)
                .OnDelete(DeleteBehavior.Restrict); // از حذف 


            modelBuilder.Entity<Order>(e =>
            {
                e.HasOne(o => o.Tenant)
                    .WithMany(t => t.Orders)
                    .HasForeignKey(o => o.TenantId)
                    .OnDelete(DeleteBehavior.Restrict); // سابقه سفارش‌ها پاک نشه

                e.Property(o => o.TotalAmount).HasPrecision(18, 2);
                e.HasIndex(o => new { o.TenantId, o.OrderDate, o.DailyNumber }).IsUnique();
                e.HasIndex(o => o.PublicToken).IsUnique();

                e.HasQueryFilter(o =>
                    _tenant.CurrentTenant != null &&
                    o.TenantId == _tenant.CurrentTenant.Id);
            });

            modelBuilder.Entity<OrderItem>(e =>
            {
                e.HasOne(i => i.Order)
                    .WithMany(o => o.Items)
                    .HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(i => i.MenuItem)
                    .WithMany()
                    .HasForeignKey(i => i.MenuItemId)
                    .OnDelete(DeleteBehavior.SetNull); // حذف غذا، سفارش قدیمی رو خراب نکنه

                e.Property(i => i.UnitPrice).HasPrecision(18, 2);

                e.HasQueryFilter(i =>
                    _tenant.CurrentTenant != null &&
                    i.Order.TenantId == _tenant.CurrentTenant.Id);
            });


            #region SeedData

            modelBuilder.Entity<AdminUser>().HasData(
                new AdminUser
                {
                    Id = 1,
                    Username = "m.astaraki",
                    PasswordHash = PasswordHelper.Hash("417572")
                });

            #region SeedData

            // سایر Seedهای موجود، مانند AdminUser، در صورت نیاز اینجا باقی بمانند.

            // خودِ تم‌ها
            modelBuilder.Entity<Theme>().HasData(
                new Theme
                {
                    Id = 1,
                    Name = "classic",
                    IsActive = true,
                    IsDark = false
                },
                new Theme
                {
                    Id = 2,
                    Name = "Modern",
                    IsActive = true,
                    IsDark = false
                }
            );

            // تنظیمات پیش‌فرض هر تم
            modelBuilder.Entity<ThemeDefaultSetting>().HasData(

                //Classic
                new ThemeDefaultSetting
                {
                    Id = 1,
                    ThemeId = 1,
                    PrimaryColor = "#8B4513",
                    SecondaryColor = "#5C3B1E",
                    BackgroundColor = "#F7F1E8",
                    CardColor = "#FFFDF9",
                    FontFamily = "Vazirmatn, sans-serif",
                    DarkMode = false,
                    CustomCss = null
                },
                //Modern
                new ThemeDefaultSetting
                {
                    Id = 2,
                    ThemeId = 2,
                    PrimaryColor = "#14B8A6",
                    SecondaryColor = "#0F172A",
                    BackgroundColor = "#F8FAFC",
                    CardColor = "#FFFFFF",
                    FontFamily = "B Titr",
                    DarkMode = false,
                    CustomCss = null
                }
            );

            #endregion

            #endregion

        }
    }
}
