using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Tenant
{
    public class TenantContext
    {
        public Data.Entities.Tenant CurrentTenant { get; set; }
    }
}
