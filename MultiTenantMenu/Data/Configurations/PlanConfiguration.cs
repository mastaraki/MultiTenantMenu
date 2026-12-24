using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Plan
// =====================================================================
public class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> b)
    {
        b.HasData(
            new Plan { Id = 1, Name = "Bronze" },
            new Plan { Id = 2, Name = "Silver" },
            new Plan { Id = 3, Name = "Gold" });
    }
}
