using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantQrPublicKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "QrPublicKey",
                schema: "dbo",
                table: "Tenants",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_QrPublicKey",
                schema: "dbo",
                table: "Tenants",
                column: "QrPublicKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tenants_QrPublicKey",
                schema: "dbo",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "QrPublicKey",
                schema: "dbo",
                table: "Tenants");
        }
    }
}
