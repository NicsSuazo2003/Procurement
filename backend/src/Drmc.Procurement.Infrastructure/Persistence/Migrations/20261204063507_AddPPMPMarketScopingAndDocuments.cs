using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPPMPMarketScopingAndDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PPMPDocuments",
                columns: table => new
                {
                    PPMPDocumentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PPMPId = table.Column<int>(type: "int", nullable: false),
                    PPMPItemId = table.Column<int>(type: "int", nullable: true),
                    DocumentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedBy = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PPMPDocuments", x => x.PPMPDocumentId);
                    table.ForeignKey(
                        name: "FK_PPMPDocuments_PPMPItems_PPMPItemId",
                        column: x => x.PPMPItemId,
                        principalTable: "PPMPItems",
                        principalColumn: "PPMPItemId");
                    table.ForeignKey(
                        name: "FK_PPMPDocuments_PPMPs_PPMPId",
                        column: x => x.PPMPId,
                        principalTable: "PPMPs",
                        principalColumn: "PPMPId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PPMPDocuments_Users_UploadedBy",
                        column: x => x.UploadedBy,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PPMPMarketScopings",
                columns: table => new
                {
                    PPMPMarketScopingId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PPMPId = table.Column<int>(type: "int", nullable: false),
                    ProjectName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    EstimatedBudget = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PeriodFrom = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PeriodTo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ExpectedDeliveryDate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RepresentativeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RepresentativeDesignation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ActivityConsultations = table.Column<bool>(type: "bit", nullable: false),
                    ActivitySummitsFora = table.Column<bool>(type: "bit", nullable: false),
                    ActivityTechnicalReports = table.Column<bool>(type: "bit", nullable: false),
                    ActivityBrochuresPublications = table.Column<bool>(type: "bit", nullable: false),
                    ActivityPriceSourcing = table.Column<bool>(type: "bit", nullable: false),
                    ActivityPhilGepsWebsite = table.Column<bool>(type: "bit", nullable: false),
                    ActivityOther = table.Column<bool>(type: "bit", nullable: false),
                    ActivityOtherText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CostEstimateStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CostEstimateRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DesignSpecStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DesignSpecRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TechnicalCriteriaStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TechnicalCriteriaRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DeliveryLeadTimeStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DeliveryLeadTimeRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StorageWarehousingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StorageWarehousingRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IdentifiedRisksStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdentifiedRisksRecommendation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PreparedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PreparedByPosition = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PreparedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApprovedByPosition = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PPMPMarketScopings", x => x.PPMPMarketScopingId);
                    table.ForeignKey(
                        name: "FK_PPMPMarketScopings_PPMPs_PPMPId",
                        column: x => x.PPMPId,
                        principalTable: "PPMPs",
                        principalColumn: "PPMPId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PPMPDocuments_PPMPId",
                table: "PPMPDocuments",
                column: "PPMPId");

            migrationBuilder.CreateIndex(
                name: "IX_PPMPDocuments_PPMPItemId",
                table: "PPMPDocuments",
                column: "PPMPItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PPMPDocuments_UploadedBy",
                table: "PPMPDocuments",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "IX_PPMPMarketScopings_PPMPId",
                table: "PPMPMarketScopings",
                column: "PPMPId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PPMPDocuments");

            migrationBuilder.DropTable(
                name: "PPMPMarketScopings");
        }
    }
}
