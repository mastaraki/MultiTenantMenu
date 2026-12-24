using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MultiTenantMenu.Migrations
{
    /// <inheritdoc />
    public partial class sssds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MenuItems_TenantId",
                table: "MenuItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategories_TenantId",
                table: "MenuCategories");

            migrationBuilder.RenameTable(
                name: "Themes",
                newName: "Themes",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "ThemeDefaultSettings",
                newName: "ThemeDefaultSettings",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "TenantUsers",
                newName: "TenantUsers",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "TenantThemeSettings",
                newName: "TenantThemeSettings",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Tenants",
                newName: "Tenants",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "TenantOrderSettings",
                newName: "TenantOrderSettings",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Plans",
                newName: "Plans",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "PlanFeatures",
                newName: "PlanFeatures",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Orders",
                newName: "Orders",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "OrderItems",
                newName: "OrderItems",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "MenuViewLogs",
                newName: "MenuViewLogs",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "MenuItems",
                newName: "MenuItems",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "MenuItemIngredients",
                newName: "MenuItemIngredients",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "MenuCategories",
                newName: "MenuCategories",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Ingredients",
                newName: "Ingredients",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Features",
                newName: "Features",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AdminUsers",
                newName: "AdminUsers",
                newSchema: "dbo");

            migrationBuilder.RenameIndex(
                name: "IX_TenantUsageStats_TenantId_LogDate",
                schema: "dbo",
                table: "TenantUsageStats",
                newName: "IX_TenantUsageStats_Tenant_LogDate");

            migrationBuilder.RenameIndex(
                name: "IX_TenantOrderSettings_TenantId_OrderType",
                schema: "dbo",
                table: "TenantOrderSettings",
                newName: "IX_TenantOrderSettings_Tenant_OrderType");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_TenantId_OrderDate_DailyNumber",
                schema: "dbo",
                table: "Orders",
                newName: "IX_Orders_Tenant_Date_DailyNumber");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_Tenant_Category_Active_Sort",
                schema: "dbo",
                table: "MenuItems",
                columns: new[] { "TenantId", "MenuCategoryId", "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_Tenant_Parent_Active_Sort",
                schema: "dbo",
                table: "MenuCategories",
                columns: new[] { "TenantId", "ParentId", "IsActive", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MenuItems_Tenant_Category_Active_Sort",
                schema: "dbo",
                table: "MenuItems");

            migrationBuilder.DropIndex(
                name: "IX_MenuCategories_Tenant_Parent_Active_Sort",
                schema: "dbo",
                table: "MenuCategories");

            migrationBuilder.RenameTable(
                name: "Themes",
                schema: "dbo",
                newName: "Themes");

            migrationBuilder.RenameTable(
                name: "ThemeDefaultSettings",
                schema: "dbo",
                newName: "ThemeDefaultSettings");

            migrationBuilder.RenameTable(
                name: "TenantUsers",
                schema: "dbo",
                newName: "TenantUsers");

            migrationBuilder.RenameTable(
                name: "TenantThemeSettings",
                schema: "dbo",
                newName: "TenantThemeSettings");

            migrationBuilder.RenameTable(
                name: "Tenants",
                schema: "dbo",
                newName: "Tenants");

            migrationBuilder.RenameTable(
                name: "TenantOrderSettings",
                schema: "dbo",
                newName: "TenantOrderSettings");

            migrationBuilder.RenameTable(
                name: "Plans",
                schema: "dbo",
                newName: "Plans");

            migrationBuilder.RenameTable(
                name: "PlanFeatures",
                schema: "dbo",
                newName: "PlanFeatures");

            migrationBuilder.RenameTable(
                name: "Orders",
                schema: "dbo",
                newName: "Orders");

            migrationBuilder.RenameTable(
                name: "OrderItems",
                schema: "dbo",
                newName: "OrderItems");

            migrationBuilder.RenameTable(
                name: "MenuViewLogs",
                schema: "dbo",
                newName: "MenuViewLogs");

            migrationBuilder.RenameTable(
                name: "MenuItems",
                schema: "dbo",
                newName: "MenuItems");

            migrationBuilder.RenameTable(
                name: "MenuItemIngredients",
                schema: "dbo",
                newName: "MenuItemIngredients");

            migrationBuilder.RenameTable(
                name: "MenuCategories",
                schema: "dbo",
                newName: "MenuCategories");

            migrationBuilder.RenameTable(
                name: "Ingredients",
                schema: "dbo",
                newName: "Ingredients");

            migrationBuilder.RenameTable(
                name: "Features",
                schema: "dbo",
                newName: "Features");

            migrationBuilder.RenameTable(
                name: "AdminUsers",
                schema: "dbo",
                newName: "AdminUsers");

            migrationBuilder.RenameIndex(
                name: "IX_TenantUsageStats_Tenant_LogDate",
                schema: "dbo",
                table: "TenantUsageStats",
                newName: "IX_TenantUsageStats_TenantId_LogDate");

            migrationBuilder.RenameIndex(
                name: "IX_TenantOrderSettings_Tenant_OrderType",
                table: "TenantOrderSettings",
                newName: "IX_TenantOrderSettings_TenantId_OrderType");

            migrationBuilder.RenameIndex(
                name: "IX_Orders_Tenant_Date_DailyNumber",
                table: "Orders",
                newName: "IX_Orders_TenantId_OrderDate_DailyNumber");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItems_TenantId",
                table: "MenuItems",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuCategories_TenantId",
                table: "MenuCategories",
                column: "TenantId");
        }
    }
}
