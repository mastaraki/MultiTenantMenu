using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class sds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Theme_ThemeId",
                table: "Tenants");

            migrationBuilder.DropForeignKey(
                name: "FK_TenantThemeSetting_Tenants_TenantId",
                table: "TenantThemeSetting");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Theme",
                table: "Theme");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TenantThemeSetting",
                table: "TenantThemeSetting");

            migrationBuilder.RenameTable(
                name: "Theme",
                newName: "Themes");

            migrationBuilder.RenameTable(
                name: "TenantThemeSetting",
                newName: "TenantThemeSettings");

            migrationBuilder.RenameIndex(
                name: "IX_TenantThemeSetting_TenantId",
                table: "TenantThemeSettings",
                newName: "IX_TenantThemeSettings_TenantId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Themes",
                table: "Themes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TenantThemeSettings",
                table: "TenantThemeSettings",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Themes_ThemeId",
                table: "Tenants",
                column: "ThemeId",
                principalTable: "Themes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TenantThemeSettings_Tenants_TenantId",
                table: "TenantThemeSettings",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Themes_ThemeId",
                table: "Tenants");

            migrationBuilder.DropForeignKey(
                name: "FK_TenantThemeSettings_Tenants_TenantId",
                table: "TenantThemeSettings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Themes",
                table: "Themes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TenantThemeSettings",
                table: "TenantThemeSettings");

            migrationBuilder.RenameTable(
                name: "Themes",
                newName: "Theme");

            migrationBuilder.RenameTable(
                name: "TenantThemeSettings",
                newName: "TenantThemeSetting");

            migrationBuilder.RenameIndex(
                name: "IX_TenantThemeSettings_TenantId",
                table: "TenantThemeSetting",
                newName: "IX_TenantThemeSetting_TenantId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Theme",
                table: "Theme",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TenantThemeSetting",
                table: "TenantThemeSetting",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Theme_ThemeId",
                table: "Tenants",
                column: "ThemeId",
                principalTable: "Theme",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TenantThemeSetting_Tenants_TenantId",
                table: "TenantThemeSetting",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
