using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drmc.Procurement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanningOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID('dbo.PlanningOptions', 'U') IS NULL
BEGIN
    CREATE TABLE [PlanningOptions] (
        [PlanningOptionId] int NOT NULL IDENTITY,
        [OptionType] nvarchar(50) NOT NULL,
        [Value] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_PlanningOptions] PRIMARY KEY ([PlanningOptionId])
    );

    CREATE UNIQUE INDEX [IX_PlanningOptions_OptionType_Value]
        ON [PlanningOptions] ([OptionType], [Value]);
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlanningOptions");
        }
    }
}
