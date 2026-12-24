using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  MenuViewLog
// =====================================================================
public class MenuViewLogConfiguration : IEntityTypeConfiguration<MenuViewLog>
{
    public void Configure(EntityTypeBuilder<MenuViewLog> b)
    {
        // فعلاً کانفیگ خاصی ندارد؛ برای تقارن ساخته شد
        // اگر بعداً index یا relationship اضافه شد، اینجا

        b.HasIndex(v => v.TenantId)
           .HasDatabaseName("IX_MenuViewLogs_TenantId");
    }
}
