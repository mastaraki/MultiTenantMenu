using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class Plan
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        public List<Tenant> Tenants { get; set; } = new();
        public List<PlanFeature> PlanFeatures { get; set; } = new();
    }

}

