using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class AddCrystalFontColors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PrimaryFontColor",
                schema: "dbo",
                table: "ThemeDefaultSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryFontColor",
                schema: "dbo",
                table: "ThemeDefaultSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimaryFontColor",
                schema: "dbo",
                table: "TenantThemeSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecondaryFontColor",
                schema: "dbo",
                table: "TenantThemeSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "PrimaryFontColor", "SecondaryFontColor" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "PrimaryFontColor", "SecondaryFontColor" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "PrimaryColor", "PrimaryFontColor", "SecondaryColor", "SecondaryFontColor" },
                values: new object[] { "#F3C53D", "#2B2522", "#2B2522", "#FFFFFF" });

            migrationBuilder.Sql("""
                UPDATE setting
                SET setting.PrimaryFontColor = COALESCE(setting.PrimaryFontColor, defaults.PrimaryFontColor),
                    setting.SecondaryFontColor = COALESCE(setting.SecondaryFontColor, defaults.SecondaryFontColor)
                FROM dbo.TenantThemeSettings AS setting
                INNER JOIN dbo.Tenants AS tenant ON tenant.Id = setting.TenantId
                INNER JOIN dbo.ThemeDefaultSettings AS defaults ON defaults.ThemeId = tenant.ThemeId
                WHERE tenant.ThemeId = 5
                  AND (setting.PrimaryFontColor IS NULL OR setting.SecondaryFontColor IS NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrimaryFontColor",
                schema: "dbo",
                table: "ThemeDefaultSettings");

            migrationBuilder.DropColumn(
                name: "SecondaryFontColor",
                schema: "dbo",
                table: "ThemeDefaultSettings");

            migrationBuilder.DropColumn(
                name: "PrimaryFontColor",
                schema: "dbo",
                table: "TenantThemeSettings");

            migrationBuilder.DropColumn(
                name: "SecondaryFontColor",
                schema: "dbo",
                table: "TenantThemeSettings");

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "PrimaryColor", "SecondaryColor" },
                values: new object[] { "#6C6B6E", "#F3C53D" });
        }
    }
}
