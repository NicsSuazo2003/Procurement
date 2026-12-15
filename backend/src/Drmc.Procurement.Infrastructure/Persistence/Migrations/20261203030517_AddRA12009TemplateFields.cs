using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRA12009TemplateFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAddendum",
                table: "PPMPs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsEarlyProcurementActivity",
                table: "APPItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPSDBMCSE",
                table: "APPItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsUpdatedInRevision",
                table: "APPItems",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAddendum",
                table: "PPMPs");

            migrationBuilder.DropColumn(
                name: "IsEarlyProcurementActivity",
                table: "APPItems");

            migrationBuilder.DropColumn(
                name: "IsPSDBMCSE",
                table: "APPItems");

            migrationBuilder.DropColumn(
                name: "IsUpdatedInRevision",
                table: "APPItems");
        }
    }
}
