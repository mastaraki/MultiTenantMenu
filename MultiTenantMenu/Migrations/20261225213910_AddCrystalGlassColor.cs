using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class AddCrystalGlassColor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GlassColor",
                schema: "dbo",
                table: "ThemeDefaultSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GlassColor",
                schema: "dbo",
                table: "TenantThemeSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "GlassColor",
                value: null);

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 2,
                column: "GlassColor",
                value: null);

            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                column: "GlassColor",
                value: "#FFFFFF");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GlassColor",
                schema: "dbo",
                table: "ThemeDefaultSettings");

            migrationBuilder.DropColumn(
                name: "GlassColor",
                schema: "dbo",
                table: "TenantThemeSettings");
        }
    }
}
