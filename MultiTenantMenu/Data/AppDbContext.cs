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
                // ۱. تعریف کلید اصلی
                entity.HasKey(s => s.TenantId);

                // ۲. ایجاد رابطه کلید خارجی با جدول Tenant
                entity.HasOne(s => s.Tenant)
                      .WithMany() // اگر در کلاس تننت UsageStats نگذاشتید این خالی می‌ماند؛ اگر گذاشتید: .WithMany(t => t.UsageStats)
                      .HasForeignKey(s => s.TenantId)
                      .OnDelete(DeleteBehavior.Cascade); // در صورت حذف تننت، آمارهای آن هم حذف شوند

                // ۳. ایجاد ایندکس یکتا و ترکیبی (حیاتی برای عملکرد و سرعت بالای دیتابیس)
                entity.HasIndex(s => new { s.TenantId, s.LogDate })
                      .IsUnique();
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
