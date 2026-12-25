using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Data.Configurations;

// =====================================================================
//  ThemeDefaultSetting
// =====================================================================
public class ThemeDefaultSettingConfiguration : IEntityTypeConfiguration<ThemeDefaultSetting>
{
    public void Configure(EntityTypeBuilder<ThemeDefaultSetting> b)
    {
        b.HasOne(s => s.Theme)
            .WithOne(t => t.DefaultSetting)
            .HasForeignKey<ThemeDefaultSetting>(s => s.ThemeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(s => s.ThemeId)
            .IsUnique()
            .HasDatabaseName("IX_ThemeDefaultSettings_ThemeId");

        b.HasData(
            new ThemeDefaultSetting
            {
                Id = 1,
                ThemeId = 1,
                PrimaryColor = "#8B4513",
                SecondaryColor = "#5C3B1E",
                BackgroundColor = "#F7F1E8",
                CardColor = "#FFFDF9",
                FontFamily = "Vazirmatn, sans-serif",
                DarkMode = false,
                CustomCss = null
            },
            new ThemeDefaultSetting
            {
                Id = 2,
                ThemeId = 2,
                PrimaryColor = "#14B8A6",
                SecondaryColor = "#0F172A",
                BackgroundColor = "#F8FAFC",
                CardColor = "#FFFFFF",
                FontFamily = "B Titr",
                DarkMode = false,
                CustomCss = null
            },
            new ThemeDefaultSetting
            {
                Id = 5,
                ThemeId = 5,
                PrimaryColor = "#F3C53D",
                SecondaryColor = "#2B2522",
                GlassColor = "#6C6B6E8C",
                PrimaryFontColor = "#2B2522",
                SecondaryFontColor = "#FFFFFF",
                BackgroundColor = "#FBF8F5",
                CardColor = "#FFFFFF",
                FontFamily = "'Vazirmatn', Tahoma, system-ui, sans-serif",
                BackgroundImage = "/Themes/Crystal/image/bg-leaves.webp",
                DarkMode = false,
                CustomCss = null
            });
    }
}
