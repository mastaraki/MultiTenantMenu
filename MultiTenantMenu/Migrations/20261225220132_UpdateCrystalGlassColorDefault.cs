using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCrystalGlassColorDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                column: "GlassColor",
                value: "#6C6B6E8C");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "dbo",
                table: "ThemeDefaultSettings",
                keyColumn: "Id",
                keyValue: 5,
                column: "GlassColor",
                value: "#FFFFFF");
        }
    }
}
