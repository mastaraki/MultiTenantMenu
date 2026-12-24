using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  MenuItem — مهم‌ترین
// =====================================================================
public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> b)
    {
        b.HasOne(i => i.MenuCategory)
            .WithMany(c => c.Items)
            .HasForeignKey(i => i.MenuCategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne(i => i.Tenant)
            .WithMany(t => t.Items)
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.NoAction);

        // ایندکس اصلی کوئری منو
        b.HasIndex(i => new { i.TenantId, i.MenuCategoryId, i.IsActive, i.SortOrder })
            .HasDatabaseName("IX_MenuItems_Tenant_Category_Active_Sort");
    }
}
