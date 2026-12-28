using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class Customer
        {
            public int Id { get; set; }
            public int TenantId { get; set; }

            [Required, MaxLength(11)]
            public string PhoneNumber { get; set; } = string.Empty;

            [MaxLength(100)] public string? Name { get; set; }
            [MaxLength(500)] public string? Address { get; set; }

            public Tenant Tenant { get; set; } = null!;
        }
    }



