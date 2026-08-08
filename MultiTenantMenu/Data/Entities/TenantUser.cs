using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class TenantUser
    {
        public int Id { get; set; }

        public int TenantId { get; set; }

        [Required]
        public string Username { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        public bool IsActive { get; set; } = true;

        //Relations

        public Tenant Tenant { get; set; }

    }
}
