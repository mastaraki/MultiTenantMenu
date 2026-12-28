namespace MultiTenantMenu.Data.Entities;

public enum TenantRouteType
{
    Slug = 1,
    Subdomain = 2,
    CustomDomain = 3
}

/// <summary>
/// آدرس‌های قبلی Tenant را نگه می‌دارد تا لینک‌ها و QRهای قدیمی بعد از تغییر آدرس از کار نیفتند.
/// </summary>
public sealed class TenantRouteAlias
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public TenantRouteType RouteType { get; set; }

    public string Value { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Tenant Tenant { get; set; } = null!;
}
