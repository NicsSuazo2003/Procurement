using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProcurementProjectsAndPreProcurement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcurementProjects",
                columns: table => new
                {
                    ProcurementProjectId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProjectTitle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ProjectClassification = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PlanningYearId = table.Column<int>(type: "int", nullable: false),
                    ModeOfProcurement = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ExecutionTrack = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FundSource = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ApprovedBudget = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsPreProcurementRequired = table.Column<bool>(type: "bit", nullable: false),
                    PreProcConferenceDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PreProcVenue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PreProcAttendees = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PreProcSpecsConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PreProcABCVerified = table.Column<bool>(type: "bit", nullable: false),
                    PreProcBiddingDocsReady = table.Column<bool>(type: "bit", nullable: false),
                    PreProcScheduleConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PreProcNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PreProcOutcome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PreProcCompletedByUserId = table.Column<int>(type: "int", nullable: true),
                    PreProcCompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailedBiddingCount = table.Column<int>(type: "int", nullable: false),
                    LastFailedBiddingDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastFailedBiddingReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MandatoryReviewDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MandatoryReviewFindings = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MandatoryReviewAction = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MandatoryReviewCompletedByUserId = table.Column<int>(type: "int", nullable: true),
                    MandatoryReviewCompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementProjects", x => x.ProcurementProjectId);
                    table.ForeignKey(
                        name: "FK_ProcurementProjects_PlanningYears_PlanningYearId",
                        column: x => x.PlanningYearId,
                        principalTable: "PlanningYears",
                        principalColumn: "PlanningYearId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementProjects_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementProjects_Users_MandatoryReviewCompletedByUserId",
                        column: x => x.MandatoryReviewCompletedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementProjects_Users_PreProcCompletedByUserId",
                        column: x => x.PreProcCompletedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcurementProjectPurchaseRequests",
                columns: table => new
                {
                    ProcurementProjectPurchaseRequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcurementProjectId = table.Column<int>(type: "int", nullable: false),
                    PurchaseRequestId = table.Column<int>(type: "int", nullable: false),
                    LinkedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementProjectPurchaseRequests", x => x.ProcurementProjectPurchaseRequestId);
                    table.ForeignKey(
                        name: "FK_ProcurementProjectPurchaseRequests_ProcurementProjects_ProcurementProjectId",
                        column: x => x.ProcurementProjectId,
                        principalTable: "ProcurementProjects",
                        principalColumn: "ProcurementProjectId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProcurementProjectPurchaseRequests_PurchaseRequests_PurchaseRequestId",
                        column: x => x.PurchaseRequestId,
                        principalTable: "PurchaseRequests",
                        principalColumn: "PurchaseRequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjectPurchaseRequests_ProcurementProjectId_PurchaseRequestId",
                table: "ProcurementProjectPurchaseRequests",
                columns: new[] { "ProcurementProjectId", "PurchaseRequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjectPurchaseRequests_PurchaseRequestId",
                table: "ProcurementProjectPurchaseRequests",
                column: "PurchaseRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjects_CreatedByUserId",
                table: "ProcurementProjects",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjects_MandatoryReviewCompletedByUserId",
                table: "ProcurementProjects",
                column: "MandatoryReviewCompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjects_PlanningYearId",
                table: "ProcurementProjects",
                column: "PlanningYearId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjects_PreProcCompletedByUserId",
                table: "ProcurementProjects",
                column: "PreProcCompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementProjects_ProjectCode",
                table: "ProcurementProjects",
                column: "ProjectCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcurementProjectPurchaseRequests");

            migrationBuilder.DropTable(
                name: "ProcurementProjects");
        }
    }
}
