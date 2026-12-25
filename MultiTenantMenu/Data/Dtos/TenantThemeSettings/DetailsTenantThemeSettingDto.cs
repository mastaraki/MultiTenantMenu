namespace MultiTenantMenu.Data.Dtos.TenantThemeSettings
{
    public class DetailsTenantThemeSettingDto
    {
        public int Id { get; set; }

        public int TenantId { get; set; }

        public string TenantName { get; set; } = string.Empty;

        public string ThemeName { get; set; } = string.Empty;

        public string? PrimaryColor { get; set; }

        public string? SecondaryColor { get; set; }

        public string? GlassColor { get; set; }

        public string? PrimaryFontColor { get; set; }

        public string? SecondaryFontColor { get; set; }

        public string? BackgroundColor { get; set; }

        public string? CardColor { get; set; }

        public string? FontFamily { get; set; }

        public string? BackgroundImage { get; set; }

        public bool DarkMode { get; set; }

        public string TenantSlug { get; set; } = string.Empty;
    }
}



