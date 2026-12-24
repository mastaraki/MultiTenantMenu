using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  PlanFeature
// =====================================================================
public class PlanFeatureConfiguration : IEntityTypeConfiguration<PlanFeature>
{
    public void Configure(EntityTypeBuilder<PlanFeature> b)
    {
        b.HasKey(pf => new { pf.PlanId, pf.FeatureId });

        b.HasData(
            new PlanFeature { PlanId = 1, FeatureId = 1 },
            new PlanFeature { PlanId = 2, FeatureId = 1 },
            new PlanFeature { PlanId = 2, FeatureId = 2 },
            new PlanFeature { PlanId = 3, FeatureId = 1 },
            new PlanFeature { PlanId = 3, FeatureId = 2 },
            new PlanFeature { PlanId = 3, FeatureId = 3 });
    }
}
