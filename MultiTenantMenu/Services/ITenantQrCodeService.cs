namespace MultiTenantMenu.Services;

public interface ITenantQrCodeService
{
    byte[] GeneratePng(MultiTenantMenu.Data.Entities.Tenant tenant);
}
