using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Order
// =====================================================================
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.HasOne(o => o.Tenant)
            .WithMany(t => t.Orders)
            .HasForeignKey(o => o.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(o => o.TotalAmount).HasPrecision(18, 2);

        b.HasIndex(o => new { o.TenantId, o.OrderDate, o.DailyNumber })
            .IsUnique()
            .HasDatabaseName("IX_Orders_Tenant_Date_DailyNumber");

        b.HasIndex(o => o.PublicToken)
            .IsUnique()
            .HasDatabaseName("IX_Orders_PublicToken");
    }
}
