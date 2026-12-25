using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  Theme
// =====================================================================
public class ThemeConfiguration : IEntityTypeConfiguration<Theme>
{
    public void Configure(EntityTypeBuilder<Theme> b)
    {
        b.HasData(
            new Theme { Id = 1, Name = "classic", IsActive = true, IsDark = false },
            new Theme { Id = 2, Name = "Modern", IsActive = true, IsDark = false },
            new Theme { Id = 5, Name = "Crystal", IsActive = true, IsDark = false });
    }
}
