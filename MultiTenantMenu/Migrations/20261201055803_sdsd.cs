using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class sdsd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TenantUsageStats",
                columns: table => new
                {
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    LogDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RequestCount = table.Column<long>(type: "bigint", nullable: false),
                    TotalBytesTransferred = table.Column<long>(type: "bigint", nullable: false),
                    TotalCpuTimeMs = table.Column<long>(type: "bigint", nullable: false),
                    TenantId1 = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantUsageStats", x => x.TenantId);
                    table.ForeignKey(
                        name: "FK_TenantUsageStats_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TenantUsageStats_Tenants_TenantId1",
                        column: x => x.TenantId1,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenantUsageStats_TenantId_LogDate",
                table: "TenantUsageStats",
                columns: new[] { "TenantId", "LogDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantUsageStats_TenantId1",
                table: "TenantUsageStats",
                column: "TenantId1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantUsageStats");
        }
    }
}
