using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

public sealed class TenantRouteAliasConfiguration : IEntityTypeConfiguration<TenantRouteAlias>
{
    public void Configure(EntityTypeBuilder<TenantRouteAlias> b)
    {
        b.Property(x => x.RouteType)
            .HasConversion<int>()
            .IsRequired();

        b.Property(x => x.Value)
            .HasMaxLength(450)
            .IsRequired();

        b.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .IsRequired();

        b.HasIndex(x => new { x.RouteType, x.Value })
            .IsUnique()
            .HasDatabaseName("IX_TenantRouteAliases_RouteType_Value");

        b.HasIndex(x => new { x.TenantId, x.CreatedAtUtc })
            .HasDatabaseName("IX_TenantRouteAliases_TenantId_CreatedAtUtc");

        b.HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
