namespace MultiTenantMenu.Data.Entities
{
    public class ThemeDefaultSetting
    {
        public int Id { get; set; }

        public int ThemeId { get; set; }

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
        public string? CustomCss { get; set; }

        public Theme Theme { get; set; } = null!;
    }
}
