using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  TenantOrderSetting
// =====================================================================
public class TenantOrderSettingConfiguration : IEntityTypeConfiguration<TenantOrderSetting>
{
    public void Configure(EntityTypeBuilder<TenantOrderSetting> b)
    {
        b.HasOne(s => s.Tenant)
            .WithMany(t => t.OrderSettings)
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(s => new { s.TenantId, s.OrderType })
            .IsUnique()
            .HasDatabaseName("IX_TenantOrderSettings_Tenant_OrderType");
    }
}
