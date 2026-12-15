using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPPMPItemTeamAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PPMPItemTeamAllocations",
                columns: table => new
                {
                    PPMPItemTeamAllocationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PPMPItemId = table.Column<int>(type: "int", nullable: false),
                    TeamId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PPMPItemTeamAllocations", x => x.PPMPItemTeamAllocationId);
                    table.ForeignKey(
                        name: "FK_PPMPItemTeamAllocations_PPMPItems_PPMPItemId",
                        column: x => x.PPMPItemId,
                        principalTable: "PPMPItems",
                        principalColumn: "PPMPItemId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PPMPItemTeamAllocations_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "TeamId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PPMPItemTeamAllocations_PPMPItemId_TeamId",
                table: "PPMPItemTeamAllocations",
                columns: new[] { "PPMPItemId", "TeamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PPMPItemTeamAllocations_TeamId",
                table: "PPMPItemTeamAllocations",
                column: "TeamId");

            migrationBuilder.Sql("""
                INSERT INTO PPMPItemTeamAllocations (PPMPItemId, TeamId, Quantity)
                SELECT PPMPItemId, TeamId, Quantity
                FROM PPMPItems
                WHERE TeamId IS NOT NULL AND Quantity > 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PPMPItemTeamAllocations");
        }
    }
}
