using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Services;

public class TenantFeatureService : ITenantFeatureService
    {
        private readonly AppDbContext _db;

        public TenantFeatureService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<PlanOption>> GetPlansAsync()
        {
            return await _db.Plans
                .OrderBy(p => p.Id)
                .Select(p => new PlanOption(
                    p.Id,
                    p.Name,
                    p.PlanFeatures.Select(pf => pf.Feature.Key).ToList()))
                .ToListAsync();
        }

        public async Task<HashSet<string>> GetFeatureKeysAsync(int tenantId)
        {
            // جدول Tenants فیلتر کوئری ندارد، پس مستقیم با tenantId کار میکنیم
            var keys = await _db.Tenants
                .Where(t => t.Id == tenantId)
                .SelectMany(t => t.Plan.PlanFeatures)
                .Select(pf => pf.Feature.Key)
                .ToListAsync();

            return keys.ToHashSet();
        }

        public async Task<bool> HasFeatureAsync(int tenantId, string featureKey)
        {
            return await _db.Tenants
                .Where(t => t.Id == tenantId)
                .SelectMany(t => t.Plan.PlanFeatures)
                .AnyAsync(pf => pf.Feature.Key == featureKey);
        }
    }


