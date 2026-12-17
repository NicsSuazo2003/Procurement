using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProcurementExecutionAndSupplierBids : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcurementExecutions",
                columns: table => new
                {
                    ProcurementExecutionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcurementProjectId = table.Column<int>(type: "int", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ExecutionTrack = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RoundNo = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PhilGEPSReferenceNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PostingDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PreBidConferenceDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubmissionDeadline = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OpeningDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SolicitationNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SelectedSupplierBidId = table.Column<int>(type: "int", nullable: true),
                    PostQualDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PostQualPassed = table.Column<bool>(type: "bit", nullable: true),
                    PostQualRemarks = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    PostQualByUserId = table.Column<int>(type: "int", nullable: true),
                    BACResolutionNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BACResolutionDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BACResolutionRemarks = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    BACRecommendedByUserId = table.Column<int>(type: "int", nullable: true),
                    BACRecommendedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NOANumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NOADate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AwardedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NOARemarks = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    AwardedByUserId = table.Column<int>(type: "int", nullable: true),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementExecutions", x => x.ProcurementExecutionId);
                    table.ForeignKey(
                        name: "FK_ProcurementExecutions_ProcurementProjects_ProcurementProjectId",
                        column: x => x.ProcurementProjectId,
                        principalTable: "ProcurementProjects",
                        principalColumn: "ProcurementProjectId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementExecutions_Users_AwardedByUserId",
                        column: x => x.AwardedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementExecutions_Users_BACRecommendedByUserId",
                        column: x => x.BACRecommendedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementExecutions_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementExecutions_Users_PostQualByUserId",
                        column: x => x.PostQualByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplierBids",
                columns: table => new
                {
                    SupplierBidId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcurementExecutionId = table.Column<int>(type: "int", nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SupplierAddress = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SupplierContact = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    PhilGEPSRegistrationNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    QuotedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeliveryDays = table.Column<int>(type: "int", nullable: true),
                    IsEligibleAndCompliant = table.Column<bool>(type: "bit", nullable: false),
                    DisqualificationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsLowestCalculatedResponsive = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierBids", x => x.SupplierBidId);
                    table.ForeignKey(
                        name: "FK_SupplierBids_ProcurementExecutions_ProcurementExecutionId",
                        column: x => x.ProcurementExecutionId,
                        principalTable: "ProcurementExecutions",
                        principalColumn: "ProcurementExecutionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_AwardedByUserId",
                table: "ProcurementExecutions",
                column: "AwardedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_BACRecommendedByUserId",
                table: "ProcurementExecutions",
                column: "BACRecommendedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_CreatedByUserId",
                table: "ProcurementExecutions",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_PostQualByUserId",
                table: "ProcurementExecutions",
                column: "PostQualByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_ProcurementProjectId",
                table: "ProcurementExecutions",
                column: "ProcurementProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementExecutions_ReferenceNumber",
                table: "ProcurementExecutions",
                column: "ReferenceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierBids_ProcurementExecutionId",
                table: "SupplierBids",
                column: "ProcurementExecutionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SupplierBids");

            migrationBuilder.DropTable(
                name: "ProcurementExecutions");
        }
    }
}
