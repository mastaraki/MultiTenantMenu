using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    public partial class CrystalColorSemantics : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "PrimaryColor", "SecondaryColor" },
                values: new object[] { "#6C6B6E", "#F3C53D" });

            migrationBuilder.Sql("""
                UPDATE setting
                SET PrimaryColor = N'#6C6B6E',
                    SecondaryColor = N'#F3C53D'
                FROM dbo.TenantThemeSettings AS setting
                INNER JOIN dbo.Tenants AS tenant ON tenant.Id = setting.TenantId
                WHERE tenant.ThemeId = 5
                  AND setting.PrimaryColor = N'#F3C53D'
                  AND setting.SecondaryColor = N'#2B2522';
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE setting
                SET PrimaryColor = N'#F3C53D',
                    SecondaryColor = N'#2B2522'
                FROM dbo.TenantThemeSettings AS setting
                INNER JOIN dbo.Tenants AS tenant ON tenant.Id = setting.TenantId
                WHERE tenant.ThemeId = 5
                  AND setting.PrimaryColor = N'#6C6B6E'
                  AND setting.SecondaryColor = N'#F3C53D';
                """);

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "PrimaryColor", "SecondaryColor" },
                values: new object[] { "#F3C53D", "#2B2522" });
        }
    }
}
