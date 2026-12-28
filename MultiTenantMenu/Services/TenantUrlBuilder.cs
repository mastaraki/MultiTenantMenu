namespace MultiTenantMenu.Services
{
    public class TenantUrlBuilder : ITenantUrlBuilder
    {
        private readonly IConfiguration _configuration;

        public TenantUrlBuilder(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string BuildMenuUrl(Data.Entities.Tenant tenant)
        {
            if (tenant == null)
                throw new ArgumentNullException(nameof(tenant));

            if (!string.IsNullOrWhiteSpace(tenant.CustomDomain))
                return $"https://{TenantRouteNormalizer.NormalizeCustomDomain(tenant.CustomDomain)}/menu";

            if (!string.IsNullOrWhiteSpace(tenant.Subdomain))
            {
                var subdomain = TenantRouteNormalizer.NormalizeSubdomain(tenant.Subdomain);
                return $"{PlatformBaseUri.Scheme}://{subdomain}.{PlatformBaseUri.Host}{PortSuffix}/menu";
            }

            if (!string.IsNullOrWhiteSpace(tenant.Slug))
                return $"{PlatformBaseUrl}/menu/{Uri.EscapeDataString(TenantRouteNormalizer.NormalizeSlug(tenant.Slug))}";

            throw new InvalidOperationException($"Tenant ({tenant.Id}) configuration is invalid.");
        }

        public string BuildQrUrl(Data.Entities.Tenant tenant)
        {
            if (tenant == null)
                throw new ArgumentNullException(nameof(tenant));

            if (tenant.QrPublicKey == Guid.Empty)
                throw new InvalidOperationException($"Tenant ({tenant.Id}) does not have a QR public key.");

            return $"{QrBaseUrl}/q/{tenant.QrPublicKey:N}";
        }

        private string PlatformBaseUrl =>
            GetBaseUrl("TenantRouting:PlatformBaseUrl", "https://kafenu.ir");

        private string QrBaseUrl =>
            GetBaseUrl("TenantRouting:QrBaseUrl", PlatformBaseUrl);

        private Uri PlatformBaseUri => new(PlatformBaseUrl);

        private string PortSuffix =>
            PlatformBaseUri.IsDefaultPort ? string.Empty : $":{PlatformBaseUri.Port}";

        private string GetBaseUrl(string key, string fallback)
        {
            var value = _configuration[key];
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                uri = new Uri(fallback);
            }

            return uri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

    }
}
