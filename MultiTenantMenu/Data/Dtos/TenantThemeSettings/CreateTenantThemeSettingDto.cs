using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.TenantThemeSettings
{
    public class CreateTenantThemeSettingDto
    {      
  
        public int Id { get; set; }

        [Required(ErrorMessage = "انتخاب رستوران الزامی است")]
        public int TenantId { get; set; }
        public string? TenantName { get; set; }

        //[Required(ErrorMessage = "انتخاب تم پایه الزامی است")]
        //public int ThemeId { get; set; }
        //public string? ThemeName { get; set; }

        public string PrimaryColor { get; set; } = "#ff6b00";
        public string SecondaryColor { get; set; } = "#2b2b2b";
        public string GlassColor { get; set; } = "#6C6B6E8C";
        public string BackgroundColor { get; set; } = "#f4f4f4";
        public string CardColor { get; set; } = "#ffffff";

        public string FontFamily { get; set; } = "Vazirmatn";
        public string? BackgroundImage { get; set; }
        public bool DarkMode { get; set; }

        // برای آپلود فایل
        public IFormFile? BackgroundImageFile { get; set; }
    }
}



