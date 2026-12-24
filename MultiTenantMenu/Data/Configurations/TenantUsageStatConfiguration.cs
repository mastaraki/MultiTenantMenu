using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  TenantUsageStat
//  توجه: ToTable حذف شد — HasDefaultSchema("dbo") پوشش می‌دهد.
//  DbSet نام "TenantUsageStats" است → جدول TenantUsageStats در dbo.
// =====================================================================
public class TenantUsageStatConfiguration : IEntityTypeConfiguration<TenantUsageStat>
{
    public void Configure(EntityTypeBuilder<TenantUsageStat> b)
    {
        b.HasKey(s => s.TenantId);

        b.HasOne(s => s.Tenant)
            .WithMany(t => t.UsageStats)
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(s => new { s.TenantId, s.LogDate })
            .IsUnique()
            .HasDatabaseName("IX_TenantUsageStats_Tenant_LogDate");
    }
}
