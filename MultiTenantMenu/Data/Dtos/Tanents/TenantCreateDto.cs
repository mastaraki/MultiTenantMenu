using MultiTenantMenu.Helpers;
using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.Tanents
{
    public class TenantCreateDto
    {
        [Required(ErrorMessage = "نام رستوران الزامی است")]
        public string Name { get; set; } = "";

        public string? Subdomain { get; set; }
        public string? CustomDomain { get; set; }

        //[Required(ErrorMessage = "انتخاب تم الزامی است")]
        //public string Theme { get; set; } = "";

        [Required(ErrorMessage = "اسلاگ الزامی است")]
        public string Slug { get; set; } = "";
        public int PlanId { get; set; } = 1; // پیشفرض Bronze

        public string? Description { get; set; }
        public string? Phone { get; set; }
        public string? Website { get; set; }
        public string? Instagram { get; set; }
        public string? Telegram { get; set; }
        public string? WhatsApp { get; set; }
        public string? WorkingTimesJson { get; set; }

        public string? Address { get; set; }

        public IFormFile? Image { get; set; }

        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "انتخاب تم الزامی است")]

        public int ThemeId { get; set; }
    }

}
