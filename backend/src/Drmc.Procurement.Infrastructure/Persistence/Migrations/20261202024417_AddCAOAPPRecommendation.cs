using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCAOAPPRecommendation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CAORecommendedAt",
                table: "APPs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CAORecommendedByUserId",
                table: "APPs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_APPs_CAORecommendedByUserId",
                table: "APPs",
                column: "CAORecommendedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_APPs_Users_CAORecommendedByUserId",
                table: "APPs",
                column: "CAORecommendedByUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM [Roles] WHERE [RoleName] = N'Chief Administrative Officer')
                  INSERT INTO [Roles] ([RoleName], [Description])
                  VALUES (N'Chief Administrative Officer', N'Recommends the Annual Procurement Plan as Chief Administrative Officer.');

                  UPDATE [Roles]
                  SET [Description] = N'Recommends the Annual Procurement Plan as Bids and Awards Committee Chairperson.'
                  WHERE [RoleName] = N'Bids and Awards Committee Chairperson';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_APPs_Users_CAORecommendedByUserId",
                table: "APPs");

            migrationBuilder.DropIndex(
                name: "IX_APPs_CAORecommendedByUserId",
                table: "APPs");

            migrationBuilder.DropColumn(
                name: "CAORecommendedAt",
                table: "APPs");

            migrationBuilder.DropColumn(
                name: "CAORecommendedByUserId",
                table: "APPs");

            migrationBuilder.Sql(
                @"DELETE role
                  FROM [Roles] AS role
                  WHERE role.[RoleName] = N'Chief Administrative Officer'
                    AND NOT EXISTS (
                      SELECT 1
                      FROM [UserRoles] AS userRole
                      WHERE userRole.[RoleId] = role.[RoleId]);

                  UPDATE [Roles]
                  SET [Description] = N'Recommends the Annual Procurement Plan as Chief Administrative Officer.'
                  WHERE [RoleName] = N'Bids and Awards Committee Chairperson';");
        }
    }
}
