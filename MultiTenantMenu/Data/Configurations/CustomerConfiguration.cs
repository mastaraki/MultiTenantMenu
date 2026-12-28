using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.HasOne(c => c.Tenant).WithMany()
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(c => new { c.TenantId, c.PhoneNumber }).IsUnique();
    }
}

