using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class dsds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "WorkingHoursJson",
                table: "Tenants",
                newName: "WorkingTimesJson");

            migrationBuilder.AddColumn<string>(
                name: "WhatsApp",
                table: "Tenants",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAvalable",
                table: "MenuItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Tag",
                table: "MenuItems",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WhatsApp",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "IsAvalable",
                table: "MenuItems");

            migrationBuilder.DropColumn(
                name: "Tag",
                table: "MenuItems");

            migrationBuilder.RenameColumn(
                name: "WorkingTimesJson",
                table: "Tenants",
                newName: "WorkingHoursJson");
        }
    }
}
