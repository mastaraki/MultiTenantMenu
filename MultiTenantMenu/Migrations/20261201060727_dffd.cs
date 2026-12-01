using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class dffd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TenantUsageStats_Tenants_TenantId1",
                table: "TenantUsageStats");

            migrationBuilder.DropIndex(
                name: "IX_TenantUsageStats_TenantId1",
                table: "TenantUsageStats");

            migrationBuilder.DropColumn(
                name: "TenantId1",
                table: "TenantUsageStats");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TenantId1",
                table: "TenantUsageStats",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantUsageStats_TenantId1",
                table: "TenantUsageStats",
                column: "TenantId1");

            migrationBuilder.AddForeignKey(
                name: "FK_TenantUsageStats_Tenants_TenantId1",
                table: "TenantUsageStats",
                column: "TenantId1",
                principalTable: "Tenants",
                principalColumn: "Id");
        }
    }
}
