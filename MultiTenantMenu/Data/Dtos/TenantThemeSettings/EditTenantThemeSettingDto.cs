using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.TenantThemeSettings
{
    public class EditTenantThemeSettingDto
    {
        public int Id { get; set; }

        [Required]
        public int TenantId { get; set; }

        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public string? GlassColor { get; set; }
        public string? PrimaryFontColor { get; set; }
        public string? SecondaryFontColor { get; set; }
        public string? BackgroundColor { get; set; }
        public string? CardColor { get; set; }
        public string? FontFamily { get; set; }
        public bool DarkMode { get; set; }

        public IFormFile? BackgroundImageFile { get; set; }

        public string? ExistingBackgroundImage { get; set; }

        public bool RemoveBackgroundImage { get; set; }
    }
}



