using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanningYearCategoryDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.PlanningYearCategories', 'DefaultEndOfProcurementActivity') IS NULL
    ALTER TABLE [PlanningYearCategories] ADD [DefaultEndOfProcurementActivity] nvarchar(7) NULL;

IF COL_LENGTH('dbo.PlanningYearCategories', 'DefaultExpectedDeliveryImplementationPeriod') IS NULL
    ALTER TABLE [PlanningYearCategories] ADD [DefaultExpectedDeliveryImplementationPeriod] nvarchar(100) NULL;

IF COL_LENGTH('dbo.PlanningYearCategories', 'DefaultModeOfProcurement') IS NULL
    ALTER TABLE [PlanningYearCategories] ADD [DefaultModeOfProcurement] nvarchar(150) NULL;

IF COL_LENGTH('dbo.PlanningYearCategories', 'DefaultSourceOfFunds') IS NULL
    ALTER TABLE [PlanningYearCategories] ADD [DefaultSourceOfFunds] nvarchar(100) NULL;

IF COL_LENGTH('dbo.PlanningYearCategories', 'DefaultStartOfProcurementActivity') IS NULL
    ALTER TABLE [PlanningYearCategories] ADD [DefaultStartOfProcurementActivity] nvarchar(7) NULL;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultEndOfProcurementActivity",
                table: "PlanningYearCategories");

            migrationBuilder.DropColumn(
                name: "DefaultExpectedDeliveryImplementationPeriod",
                table: "PlanningYearCategories");

            migrationBuilder.DropColumn(
                name: "DefaultModeOfProcurement",
                table: "PlanningYearCategories");

            migrationBuilder.DropColumn(
                name: "DefaultSourceOfFunds",
                table: "PlanningYearCategories");

            migrationBuilder.DropColumn(
                name: "DefaultStartOfProcurementActivity",
                table: "PlanningYearCategories");
        }
    }
}
