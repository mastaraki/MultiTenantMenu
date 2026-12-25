namespace MultiTenantMenu.Data.Dtos.TenantThemeSettings
{
    public class TenantThemeSettingDto
    {
        public int Id { get; set; }

        public int TenantId { get; set; }
        public string TenantName { get; set; }

        //public int ThemeId { get; set; }
        public string ThemeName { get; set; }

        public string? PrimaryColor { get; set; }
        public string? SecondaryColor { get; set; }
        public string? GlassColor { get; set; }
        public string? BackgroundColor { get; set; }

        public string? FontFamily { get; set; }

        public string? BackgroundImage { get; set; }

        public bool DarkMode { get; set; }
    }


}



