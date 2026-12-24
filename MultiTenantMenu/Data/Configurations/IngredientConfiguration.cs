using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Ingredient
// =====================================================================
public class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> b)
    {
        b.HasOne(i => i.Tenant)
            .WithMany()
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(i => i.TenantId)
            .HasDatabaseName("IX_Ingredients_TenantId");
    }
}
