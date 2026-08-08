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
        public DbSet<MenuViewLog> MenuViewLogs { get; set; }
        public DbSet<Theme> Themes { get; set; }
        public DbSet<TenantThemeSetting> TenantThemeSettings { get; set; }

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
                .HasForeignKey<TenantThemeSetting>(s => s.TenantId);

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

            // ------------------------
            // Global Query Filters
            // ------------------------

            //modelBuilder.Entity<MenuCategory>()
            //    .HasQueryFilter(c =>
            //        _tenant.CurrentTenant != null &&
            //        c.TenantId == _tenant.CurrentTenant.Id);

            //modelBuilder.Entity<MenuItem>()
            //    .HasQueryFilter(m =>
            //        _tenant.CurrentTenant != null &&
            //        m.TenantId == _tenant.CurrentTenant.Id);

            modelBuilder.Entity<MenuViewLog>()
                .HasQueryFilter(v =>
                    _tenant.CurrentTenant != null &&
                    v.TenantId == _tenant.CurrentTenant.Id);

            modelBuilder.Entity<TenantUser>()
                .HasQueryFilter(v =>
                    _tenant.CurrentTenant != null &&
                    v.TenantId == _tenant.CurrentTenant.Id);

            #region SeedData

            modelBuilder.Entity<AdminUser>().HasData(
                new AdminUser
                {
                    Id = 1,
                    Username = "m.astaraki",
                    PasswordHash = PasswordHelper.Hash("417572")
                });

            #endregion
        }
    }
}
