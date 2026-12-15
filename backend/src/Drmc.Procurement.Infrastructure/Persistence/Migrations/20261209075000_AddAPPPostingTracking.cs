using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAPPPostingTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.APPs', 'GppbSubmittedAt') IS NULL
    ALTER TABLE [APPs] ADD [GppbSubmittedAt] datetime2 NULL;

IF COL_LENGTH('dbo.APPs', 'PostingReference') IS NULL
    ALTER TABLE [APPs] ADD [PostingReference] nvarchar(300) NULL;

IF COL_LENGTH('dbo.APPs', 'TransparencyPostedAt') IS NULL
    ALTER TABLE [APPs] ADD [TransparencyPostedAt] datetime2 NULL;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GppbSubmittedAt",
                table: "APPs");

            migrationBuilder.DropColumn(
                name: "PostingReference",
                table: "APPs");

            migrationBuilder.DropColumn(
                name: "TransparencyPostedAt",
                table: "APPs");
        }
    }
}
