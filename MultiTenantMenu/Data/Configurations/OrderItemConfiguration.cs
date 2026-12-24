using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  OrderItem
// =====================================================================
public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(i => i.MenuItem)
            .WithMany()
            .HasForeignKey(i => i.MenuItemId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Property(i => i.UnitPrice).HasPrecision(18, 2);

        // 👇 این دو اضافه شود
        b.HasIndex(i => i.OrderId)
            .HasDatabaseName("IX_OrderItems_OrderId");

        b.HasIndex(i => i.MenuItemId)
            .HasDatabaseName("IX_OrderItems_MenuItemId");
    }
}
