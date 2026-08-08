namespace MultiTenantMenu.Services
{
    public interface ITenantResolver
    {

        public Task<Data.Entities.Tenant?> ResolveAsync(
    string host,
    string? slug,
    string? subdomain,
    string? customDomain);

    }
}
