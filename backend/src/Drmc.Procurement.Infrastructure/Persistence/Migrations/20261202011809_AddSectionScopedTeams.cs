using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSectionScopedTeams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teams_DepartmentId_TeamCode",
                table: "Teams");

            migrationBuilder.AddColumn<int>(
                name: "SectionId",
                table: "Teams",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_DepartmentId_TeamCode",
                table: "Teams",
                columns: new[] { "DepartmentId", "TeamCode" },
                unique: true,
                filter: "[SectionId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_SectionId_TeamCode",
                table: "Teams",
                columns: new[] { "SectionId", "TeamCode" },
                unique: true,
                filter: "[SectionId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Teams_DepartmentSections_SectionId",
                table: "Teams",
                column: "SectionId",
                principalTable: "DepartmentSections",
                principalColumn: "SectionId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Teams_DepartmentSections_SectionId",
                table: "Teams");

            migrationBuilder.DropIndex(
                name: "IX_Teams_DepartmentId_TeamCode",
                table: "Teams");

            migrationBuilder.DropIndex(
                name: "IX_Teams_SectionId_TeamCode",
                table: "Teams");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "Teams");

            migrationBuilder.CreateIndex(
                name: "IX_Teams_DepartmentId_TeamCode",
                table: "Teams",
                columns: new[] { "DepartmentId", "TeamCode" },
                unique: true);
        }
    }
}
