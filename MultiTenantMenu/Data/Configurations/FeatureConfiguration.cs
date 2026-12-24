using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Feature
// =====================================================================
public class FeatureConfiguration : IEntityTypeConfiguration<Feature>
{
    public void Configure(EntityTypeBuilder<Feature> b)
    {
        b.HasIndex(f => f.Key)
            .IsUnique()
            .HasDatabaseName("IX_Features_Key");

        b.HasData(
            new Feature { Id = 1, Key = FeatureKeys.Ordering, Title = "ثبت سفارش", IsBuiltIn = true },
            new Feature { Id = 2, Key = FeatureKeys.PerTableQr, Title = "QR اختصاصی میز", IsBuiltIn = true },
            new Feature { Id = 3, Key = FeatureKeys.OnlinePayment, Title = "پرداخت آنلاین", IsBuiltIn = true });
    }
}
