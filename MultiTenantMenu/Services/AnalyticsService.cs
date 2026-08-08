using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;

namespace MultiTenantMenu.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly AppDbContext _db;

        public AnalyticsService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<MenuAnalyticsDto> GetAnalyticsAsync(int tenantId)
        {
            var now = DateTime.UtcNow;

            return new MenuAnalyticsDto
            {
                Today = await _db.MenuViewLogs.CountAsync(x => x.TenantId == tenantId && x.ViewedAt.Date == now.Date),
                Last7Days = await _db.MenuViewLogs.CountAsync(x => x.TenantId == tenantId && x.ViewedAt >= now.AddDays(-7)),
                Last30Days = await _db.MenuViewLogs.CountAsync(x => x.TenantId == tenantId && x.ViewedAt >= now.AddDays(-30)),

                Recent = await _db.MenuViewLogs
                    .Where(x => x.TenantId == tenantId)
                    .OrderByDescending(x => x.ViewedAt)
                    .Take(20)
                    .ToListAsync()
            };
        }
    }

    public class MenuAnalyticsDto
    {
        public int Today { get; set; }
        public int Last7Days { get; set; }
        public int Last30Days { get; set; }
        public List<MenuViewLog> Recent { get; set; }
    }
}
