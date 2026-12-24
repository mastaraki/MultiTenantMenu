using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;

namespace MultiTenantMenu.Services;

public class FeatureService
{
    private readonly AppDbContext _db;
    public FeatureService(AppDbContext db) => _db = db;

    public async Task<HashSet<string>> GetTenantFeaturesAsync(int tenantId)
    {
        var keys = await _db.Tenants
            .Where(t => t.Id == tenantId)
            .SelectMany(t => t.Plan.PlanFeatures.Select(pf => pf.Feature.Key))
            .ToListAsync();

        return keys.ToHashSet();
    }
}
