using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class adad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategories_MenuCategories_ParentId",
                table: "MenuCategories");

            migrationBuilder.AddForeignKey(
                name: "FK_MenuCategories_MenuCategories_ParentId",
                table: "MenuCategories",
                column: "ParentId",
                principalTable: "MenuCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MenuCategories_MenuCategories_ParentId",
                table: "MenuCategories");

            migrationBuilder.AddForeignKey(
                name: "FK_MenuCategories_MenuCategories_ParentId",
                table: "MenuCategories",
                column: "ParentId",
                principalTable: "MenuCategories",
                principalColumn: "Id");
        }
    }
}
