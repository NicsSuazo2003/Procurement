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
            migrationBuilder.AddColumn<string>(
                name: "DefaultEndOfProcurementActivity",
                table: "PlanningYearCategories",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultExpectedDeliveryImplementationPeriod",
                table: "PlanningYearCategories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultModeOfProcurement",
                table: "PlanningYearCategories",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultSourceOfFunds",
                table: "PlanningYearCategories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DefaultStartOfProcurementActivity",
                table: "PlanningYearCategories",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: true);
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
