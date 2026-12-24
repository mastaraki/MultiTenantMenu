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

        [MaxLength(11)]
        public string? PhoneNumber { get; set; }   // جدید: برای ورود با کد پیامکی

        public bool IsActive { get; set; } = true;

        //Relations

        public Tenant Tenant { get; set; }

    }
}
