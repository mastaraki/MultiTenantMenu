using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  AdminUser
// =====================================================================
public class AdminUserConfiguration : IEntityTypeConfiguration<AdminUser>
{
    public void Configure(EntityTypeBuilder<AdminUser> b)
    {
        b.HasData(new AdminUser
        {
            Id = 1,
            Username = "m.astaraki",
            PasswordHash = PasswordHelper.Hash("417572")
        });
    }
}

