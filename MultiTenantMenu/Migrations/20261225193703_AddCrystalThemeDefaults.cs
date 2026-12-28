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
                DECLARE @CrystalId int;
                DECLARE @CrystalCount int;

                SELECT
                    @CrystalCount = COUNT(*),
                    @CrystalId = MIN(Id)
                FROM dbo.Themes
                WHERE Name = N'Crystal';

                IF @CrystalCount > 1
                    THROW 51000, 'More than one Crystal theme exists; resolve the duplicate themes before migrating.', 1;

                IF EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = 5 AND Name <> N'Crystal')
                    THROW 51001, 'Theme ID 5 is already assigned to another theme.', 1;

                IF @CrystalId IS NOT NULL AND @CrystalId <> 5
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM dbo.ThemeDefaultSettings
                        WHERE ThemeId = @CrystalId
                        GROUP BY ThemeId
                        HAVING COUNT(*) > 1
                    )
                        THROW 51002, 'Crystal has multiple default settings rows; resolve them before migrating.', 1;

                    IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId NOT IN (@CrystalId, 5))
                        THROW 51003, 'Theme default ID 5 is already assigned to another theme.', 1;

                    IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE ThemeId = 5 AND Id <> 5)
                        THROW 51004, 'Theme 5 already has a default row with a different ID.', 1;

                    IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE ThemeId = @CrystalId)
                       AND EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId = 5)
                        THROW 51005, 'Both old and new Crystal default rows exist; resolve the duplicate settings before migrating.', 1;

                    IF NOT EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = 5 AND Name = N'Crystal')
                    BEGIN
                        SET IDENTITY_INSERT dbo.Themes ON;
                        INSERT INTO dbo.Themes (Id, IsActive, IsDark, Name)
                        SELECT 5, IsActive, IsDark, Name
                        FROM dbo.Themes
                        WHERE Id = @CrystalId;
                        SET IDENTITY_INSERT dbo.Themes OFF;
                    END;

                    IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId = @CrystalId)
                    BEGIN
                        UPDATE dbo.ThemeDefaultSettings
                        SET ThemeId = 5
                        WHERE Id = 5 AND ThemeId = @CrystalId;
                    END
                    ELSE IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE ThemeId = @CrystalId)
                    BEGIN
                        SET IDENTITY_INSERT dbo.ThemeDefaultSettings ON;
                        INSERT INTO dbo.ThemeDefaultSettings
                            (Id, BackgroundColor, BackgroundImage, CardColor, CustomCss, DarkMode,
                             FontFamily, PrimaryColor, SecondaryColor, ThemeId)
                        SELECT
                            5, BackgroundColor, BackgroundImage, CardColor, CustomCss, DarkMode,
                            FontFamily, PrimaryColor, SecondaryColor, 5
                        FROM dbo.ThemeDefaultSettings
                        WHERE ThemeId = @CrystalId;
                        SET IDENTITY_INSERT dbo.ThemeDefaultSettings OFF;

                        DELETE FROM dbo.ThemeDefaultSettings WHERE ThemeId = @CrystalId;
                    END;

                    UPDATE dbo.Tenants
                    SET ThemeId = 5
                    WHERE ThemeId = @CrystalId;

                    DELETE FROM dbo.Themes
                    WHERE Id = @CrystalId;
                END
                ELSE IF @CrystalId IS NULL
                    AND NOT EXISTS (SELECT 1 FROM dbo.Themes WHERE Id = 5 AND Name = N'Crystal')
                BEGIN
                    SET IDENTITY_INSERT dbo.Themes ON;
                    INSERT INTO dbo.Themes (Id, IsActive, IsDark, Name)
                    VALUES (5, 1, 0, N'Crystal');
                    SET IDENTITY_INSERT dbo.Themes OFF;
                END;

                IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE Id = 5 AND ThemeId <> 5)
                    THROW 51006, 'Theme default ID 5 is already assigned to another theme.', 1;

                IF EXISTS (SELECT 1 FROM dbo.ThemeDefaultSettings WHERE ThemeId = 5 AND Id <> 5)
                    THROW 51007, 'Crystal has a default row with an unexpected ID.', 1;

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
