using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Services;

public static class TenantRouteNormalizer
{
    public static string NormalizeSlug(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        try
        {
            value = Uri.UnescapeDataString(value);
        }
        catch (UriFormatException)
        {
            // اگر مقدار ورودی encoding ناقص داشته باشد، همان متن تمیزشده استفاده می‌شود.
        }

        return value.Trim().ToLowerInvariant();
    }

    public static string NormalizeSubdomain(string value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().Trim('.').ToLowerInvariant();

    public static string NormalizeCustomDomain(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var candidate = value.Trim();
        if (!candidate.Contains("://", StringComparison.Ordinal))
            candidate = $"https://{candidate}";

        if (Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
            return uri.Host.TrimEnd('.').ToLowerInvariant();

        return value.Trim().TrimEnd('/').ToLowerInvariant();
    }

    public static string Normalize(TenantRouteType routeType, string value) =>
        routeType switch
        {
            TenantRouteType.Slug => NormalizeSlug(value),
            TenantRouteType.Subdomain => NormalizeSubdomain(value),
            TenantRouteType.CustomDomain => NormalizeCustomDomain(value),
            _ => value.Trim().ToLowerInvariant()
        };
}
