using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Services
{
    public class TenantUsageTracker : ITenantUsageTracker
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public TenantUsageTracker(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public async Task RecordAsync(int tenantId, long bytes, long durationMs)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var today = DateOnly.FromDateTime(DateTime.UtcNow);

                // پیدا کردن رکورد امروز برای این تننت
                var stat = await dbContext.TenantUsageStats
                    .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.LogDate == today);

                if (stat == null)
                {
                    stat = new TenantUsageStat
                    {
                        TenantId = tenantId,
                        LogDate = today,
                        RequestCount = 1,
                        TotalBytesTransferred = bytes,
                        TotalCpuTimeMs = durationMs
                    };
                    dbContext.TenantUsageStats.Add(stat);
                }
                else
                {
                    stat.RequestCount++;
                    stat.TotalBytesTransferred += bytes;
                    stat.TotalCpuTimeMs += durationMs;
                }

                await dbContext.SaveChangesAsync();
            }
            catch
            {
                // لاگ خطا در صورت بروز مشکل در ثبت متریک، تا جریان اصلی سایت متوقف نشود
            }
        }
    }

    }
