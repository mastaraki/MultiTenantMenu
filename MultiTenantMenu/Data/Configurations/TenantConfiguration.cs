using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Tenant
//  توجه: ToTable حذف شد — HasDefaultSchema("dbo") در AppDbContext
//  همه‌چیز را پوشش می‌دهد. DbSet نام "Tenants" است → جدول Tenants.
// =====================================================================
public class TenantConfiguration : IEntityTypeConfiguration<Entities.Tenant>
{
    public void Configure(EntityTypeBuilder<Entities.Tenant> b)
    {
        // پیش‌فرض PlanId = 1 (Bronze)
        b.Property(t => t.PlanId).HasDefaultValue(1);

        // Tenant → Theme
        b.HasOne(t => t.Theme)
            .WithMany(th => th.Tenants)
            .HasForeignKey(t => t.ThemeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tenant → Plan
        b.HasOne(t => t.Plan)
            .WithMany(p => p.Tenants)
            .HasForeignKey(t => t.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tenant → ThemeSetting (one-to-one) از سمت TenantThemeSetting کانفیگ می‌شود
    }
}
