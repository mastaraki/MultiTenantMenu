using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.Tanents
{
    public class TenantEditDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "نام رستوران الزامی است")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Slug الزامی است")]
        public string Slug { get; set; }

        public string? Subdomain { get; set; }

        public string? CustomDomain { get; set; }
        public int PlanId { get; set; } = 1; // پیشفرض Bronze

        public string? Website { get; set; }

        public string? Instagram { get; set; }

        public string? Telegram { get; set; }
        public string? WhatsApp { get; set; }

        public string? WorkingTimesJson { get; set; }

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? Description { get; set; }       

        public string? CurrentImage { get; set; }

        public IFormFile? Image { get; set; }

        public bool IsActive { get; set; }

        [Required(ErrorMessage = "انتخاب تم الزامی است")]

        public int ThemeId { get; set; }

        public List<TenantOrderSettingDto> OrderSettings { get; set; } = new();
    }


}
