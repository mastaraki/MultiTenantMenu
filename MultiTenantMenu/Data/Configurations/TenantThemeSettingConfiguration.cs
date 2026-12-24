using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  TenantThemeSetting
// =====================================================================
public class TenantThemeSettingConfiguration : IEntityTypeConfiguration<TenantThemeSetting>
{
    public void Configure(EntityTypeBuilder<TenantThemeSetting> b)
    {
        b.HasOne(s => s.Tenant)
            .WithOne(t => t.ThemeSetting)
            .HasForeignKey<TenantThemeSetting>(s => s.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(s => s.TenantId)
            .IsUnique()
            .HasDatabaseName("IX_TenantThemeSettings_TenantId");
    }
}
