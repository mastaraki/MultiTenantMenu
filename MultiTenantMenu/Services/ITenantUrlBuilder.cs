namespace MultiTenantMenu.Services
{
    public interface ITenantUrlBuilder
    {
        string BuildMenuUrl(Data.Entities.Tenant tenant);
        string BuildQrUrl(Data.Entities.Tenant tenant);
    }

}
