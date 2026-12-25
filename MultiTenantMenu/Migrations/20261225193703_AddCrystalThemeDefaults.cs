using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class AddCrystalThemeDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.Themes WHERE Name = N'Crystal' AND Id <> 5)
                    THROW 51000, 'Crystal already exists with a different Theme ID.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = 5 AND Name <> N'Crystal')
                    THROW 51001, 'Theme ID 5 is already assigned to another theme.', 1;

                IF NOT EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = 5 AND Name = N'Crystal')
                BEGIN
                    SET IDENTITY_INSERT dbo.Themes ON;
                    INSERT INTO dbo.Themes (Id, IsActive, IsDark, Name)
                    VALUES (5, 1, 0, N'Crystal');
                    SET IDENTITY_INSERT dbo.Themes OFF;
                END;

                IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId <> 5)
                    THROW 51002, 'Theme default ID 5 is already assigned to another theme.', 1;

                IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE ThemeId = 5 AND Id <> 5)
                    THROW 51003, 'Crystal already has a default row with a different ID.', 1;

                IF NOT EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId = 5)
                BEGIN
                    SET IDENTITY_INSERT dbo.ThemeDefaultSettings ON;
                    INSERT INTO dbo.ThemeDefaultSettings
                        (Id, BackgroundColor, BackgroundImage, CardColor, CustomCss, DarkMode,
                         FontFamily, PrimaryColor, SecondaryColor, ThemeId)
                    VALUES
                        (5, N'#FBF8F5', N'/Themes/Crystal/image/bg-leaves.webp', N'#FFFFFF', NULL, 0,
                         N'''Vazirmatn'', Tahoma, system-ui, sans-serif', N'#F3C53D', N'#2B2522', 5);
                    SET IDENTITY_INSERT dbo.ThemeDefaultSettings OFF;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM dbo.ThemeDefaultSettings
                WHERE Id = 5
                  AND ThemeId = 5
                  AND PrimaryColor = N'#F3C53D'
                  AND SecondaryColor = N'#2B2522'
                  AND BackgroundColor = N'#FBF8F5'
                  AND CardColor = N'#FFFFFF'
                  AND FontFamily = N'''Vazirmatn'', Tahoma, system-ui, sans-serif'
                  AND BackgroundImage = N'/Themes/Crystal/image/bg-leaves.webp'
                  AND DarkMode = 0
                  AND CustomCss IS NULL;
                """);
        }
    }
}
