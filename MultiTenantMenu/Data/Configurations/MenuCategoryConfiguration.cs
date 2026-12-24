using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  MenuCategory — مهم‌ترین
// =====================================================================
public class MenuCategoryConfiguration : IEntityTypeConfiguration<MenuCategory>
{
    public void Configure(EntityTypeBuilder<MenuCategory> b)
    {
        // Self reference
        b.HasOne(c => c.Parent)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Category → Tenant
        b.HasOne(c => c.Tenant)
            .WithMany(t => t.Categories)
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.NoAction);

        // ایندکس اصلی کوئری منو
        b.HasIndex(c => new { c.TenantId, c.ParentId, c.IsActive, c.SortOrder })
            .HasDatabaseName("IX_MenuCategories_Tenant_Parent_Active_Sort");
    }
}
