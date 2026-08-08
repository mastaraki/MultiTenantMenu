using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.Themes
{
    public class ThemeCreateDto
    {
        [Required(ErrorMessage = "نام تم الزامی است")]
        [Display(Name = "نام تم")]
        [MaxLength(100, ErrorMessage = "نام تم نمی‌تواند بیشتر از ۱۰۰ کاراکتر باشد")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "نام فایل CSS الزامی است")]
        [Display(Name = "نام فایل CSS")]
        [RegularExpression(@"^[a-zA-Z0-9_\-\.]+\.css$", ErrorMessage = "فرمت فایل باید با پسوند css. و بدون کاراکترهای غیرمجاز باشد")]
        public string CssFile { get; set; } = string.Empty;

        [Display(Name = "تم تاریک")]
        public bool IsDark { get; set; }

        [Display(Name = "فعال")]
        public bool IsActive { get; set; } = true;
    }
}
