using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;

namespace MultiTenantMenu.Services
{
    public class TenantResolver : ITenantResolver
    {
        private readonly AppDbContext _db;

        public TenantResolver(AppDbContext db)
        {
            _db = db;
        }

        public async Task<Data.Entities.Tenant?> ResolveAsync(
            string host,
            string? slug,
            string? subdomain,
            string? customDomain)
        {
            host = host?.ToLower();

            // 1) Custom Domain → Highest Priority
            if (!string.IsNullOrWhiteSpace(customDomain))
            {
                var tenant = await _db.Tenants
                    .FirstOrDefaultAsync(t => t.CustomDomain == customDomain);

                if (tenant != null)
                    return tenant;
            }

            // 2) Subdomain
            if (!string.IsNullOrWhiteSpace(subdomain))
            {
                var tenant = await _db.Tenants
                    .FirstOrDefaultAsync(t => t.Subdomain == subdomain);

                if (tenant != null)
                    return tenant;
            }

            // 3) Slug (/menu/{slug})
            if (!string.IsNullOrWhiteSpace(slug))
            {
                var tenant = await _db.Tenants
                    .FirstOrDefaultAsync(t => t.Slug == slug);

                if (tenant != null)
                    return tenant;
            }

            return null;
        }
    }

    }
