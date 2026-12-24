using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  TenantUser
// =====================================================================
public class TenantUserConfiguration : IEntityTypeConfiguration<TenantUser>
{
    public void Configure(EntityTypeBuilder<TenantUser> b)
    {
        b.HasOne(u => u.Tenant)
            .WithMany(t => t.TenantUsers)
            .HasForeignKey(u => u.TenantId);

        b.HasIndex(u => u.TenantId)
            .HasDatabaseName("IX_TenantUsers_TenantId");

        b.HasIndex(u => u.PhoneNumber)
            .IsUnique()
            .HasDatabaseName("IX_TenantUsers_PhoneNumber");
    }
}
