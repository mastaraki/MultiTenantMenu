using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using TenantEntity = MultiTenantMenu.Data.Entities.Tenant;

namespace MultiTenantMenu.Services;

public class TenantResolver : ITenantResolver
{
    private readonly AppDbContext _db;

    public TenantResolver(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TenantEntity?> ResolveAsync(
        string host,
        string? slug,
        string? subdomain,
        string? customDomain)
    {
        var normalizedCustomDomain = string.IsNullOrWhiteSpace(customDomain)
            ? string.Empty
            : TenantRouteNormalizer.NormalizeCustomDomain(customDomain);
        var normalizedSubdomain = string.IsNullOrWhiteSpace(subdomain)
            ? string.Empty
            : TenantRouteNormalizer.NormalizeSubdomain(subdomain);
        var normalizedSlug = string.IsNullOrWhiteSpace(slug)
            ? string.Empty
            : TenantRouteNormalizer.NormalizeSlug(slug);

        // دامنه اختصاصی اولویت اول را دارد.
        if (normalizedCustomDomain.Length > 0)
        {
            var tenant = await _db.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.CustomDomain == normalizedCustomDomain || t.CustomDomain == customDomain);

            if (tenant != null)
                return tenant;

            tenant = await ResolveByAliasAsync(TenantRouteType.CustomDomain, normalizedCustomDomain);
            if (tenant != null)
                return tenant;
        }

        // بعد از دامنه اختصاصی، ساب‌دامین بررسی می‌شود.
        if (normalizedSubdomain.Length > 0)
        {
            var tenant = await _db.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Subdomain == normalizedSubdomain || t.Subdomain == subdomain);

            if (tenant != null)
                return tenant;

            tenant = await ResolveByAliasAsync(TenantRouteType.Subdomain, normalizedSubdomain);
            if (tenant != null)
                return tenant;
        }

        // در نهایت اسلاگ فعلی و سپس اسلاگ‌های قدیمی بررسی می‌شوند.
        if (normalizedSlug.Length > 0)
        {
            var tenant = await _db.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Slug == normalizedSlug || t.Slug == slug);

            if (tenant != null)
                return tenant;

            tenant = await ResolveByAliasAsync(TenantRouteType.Slug, normalizedSlug);
            if (tenant != null)
                return tenant;
        }

        return null;
    }

    public Task<TenantEntity?> ResolveByQrKeyAsync(Guid qrPublicKey)
    {
        return _db.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.QrPublicKey == qrPublicKey);
    }

    private Task<TenantEntity?> ResolveByAliasAsync(TenantRouteType routeType, string value)
    {
        return _db.TenantRouteAliases
            .AsNoTracking()
            .Where(a => a.RouteType == routeType && a.Value == value)
            .Select(a => a.Tenant)
            .FirstOrDefaultAsync();
    }
}
