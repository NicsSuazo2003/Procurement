using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanningLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ApprovedWFPBudget",
                table: "PPMPs",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PBDCApprovedAt",
                table: "PPMPs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PBDCRecordNumber",
                table: "PPMPs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PBDCRemarks",
                table: "PPMPs",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PBDCReviewedAt",
                table: "PPMPs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PBDCStatus",
                table: "PPMPs",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PPMPNumber",
                table: "PPMPs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlanType",
                table: "PPMPs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExpectedDeliveryPeriod",
                table: "PPMPItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FundSource",
                table: "PPMPItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreProcurementConferenceMonth",
                table: "PPMPItems",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProcurementEndMonth",
                table: "PPMPItems",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProcurementStartMonth",
                table: "PPMPItems",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecommendedProcurementMode",
                table: "PPMPItems",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Remarks",
                table: "PPMPItems",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupportingDocuments",
                table: "PPMPItems",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "APPType",
                table: "APPs",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RevisedReason",
                table: "APPs",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "APPApprovals",
                columns: table => new
                {
                    APPApprovalId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    APPId = table.Column<int>(type: "int", nullable: false),
                    ApprovedBy = table.Column<int>(type: "int", nullable: false),
                    ApprovalStage = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ActedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APPApprovals", x => x.APPApprovalId);
                    table.ForeignKey(
                        name: "FK_APPApprovals_APPs_APPId",
                        column: x => x.APPId,
                        principalTable: "APPs",
                        principalColumn: "APPId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_APPApprovals_Users_ApprovedBy",
                        column: x => x.ApprovedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "APPDistributions",
                columns: table => new
                {
                    APPDistributionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    APPId = table.Column<int>(type: "int", nullable: false),
                    RecipientUnit = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DistributedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DistributedBy = table.Column<int>(type: "int", nullable: false),
                    AcknowledgedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AcknowledgedBy = table.Column<int>(type: "int", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APPDistributions", x => x.APPDistributionId);
                    table.ForeignKey(
                        name: "FK_APPDistributions_APPs_APPId",
                        column: x => x.APPId,
                        principalTable: "APPs",
                        principalColumn: "APPId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_APPDistributions_Users_AcknowledgedBy",
                        column: x => x.AcknowledgedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APPDistributions_Users_DistributedBy",
                        column: x => x.DistributedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_APPApprovals_APPId",
                table: "APPApprovals",
                column: "APPId");

            migrationBuilder.CreateIndex(
                name: "IX_APPApprovals_ApprovedBy",
                table: "APPApprovals",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_APPDistributions_AcknowledgedBy",
                table: "APPDistributions",
                column: "AcknowledgedBy");

            migrationBuilder.CreateIndex(
                name: "IX_APPDistributions_APPId",
                table: "APPDistributions",
                column: "APPId");

            migrationBuilder.CreateIndex(
                name: "IX_APPDistributions_DistributedBy",
                table: "APPDistributions",
                column: "DistributedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APPApprovals");

            migrationBuilder.DropTable(
                name: "APPDistributions");

            migrationBuilder.DropColumn(
                name: "ApprovedWFPBudget",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PBDCApprovedAt",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PBDCRecordNumber",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PBDCRemarks",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PBDCReviewedAt",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PBDCStatus",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PPMPNumber",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "PlanType",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "ExpectedDeliveryPeriod",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "FundSource",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "PreProcurementConferenceMonth",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "ProcurementEndMonth",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "ProcurementStartMonth",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "RecommendedProcurementMode",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "Remarks",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "SupportingDocuments",
                table: "PPMPItems");

            migrationBuilder.DropColumn(
                name: "APPType",
                table: "APPs");

            migrationBuilder.DropColumn(
                name: "RevisedReason",
                table: "APPs");
        }
    }
}
