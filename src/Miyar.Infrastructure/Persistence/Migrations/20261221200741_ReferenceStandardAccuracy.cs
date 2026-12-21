using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReferenceStandardAccuracy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Accuracy",
                table: "ReferenceStandards",
                type: "TEXT",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AccuracyUnit",
                table: "ReferenceStandards",
                type: "TEXT",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Accuracy",
                table: "ReferenceStandards");

            migrationBuilder.DropColumn(
                name: "AccuracyUnit",
                table: "ReferenceStandards");
        }
    }
}
