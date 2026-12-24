using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  MenuItemIngredient
// =====================================================================
public class MenuItemIngredientConfiguration : IEntityTypeConfiguration<MenuItemIngredient>
{
    public void Configure(EntityTypeBuilder<MenuItemIngredient> b)
    {
        b.HasKey(mi => new { mi.MenuItemId, mi.IngredientId });

        b.HasOne(mi => mi.MenuItem)
            .WithMany(m => m.MenuItemIngredients)
            .HasForeignKey(mi => mi.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(mi => mi.Ingredient)
            .WithMany(i => i.MenuItemIngredients)
            .HasForeignKey(mi => mi.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);

        // ایندکس جهت معکوس
        b.HasIndex(mi => mi.IngredientId)
            .HasDatabaseName("IX_MenuItemIngredients_IngredientId");
    }
}
