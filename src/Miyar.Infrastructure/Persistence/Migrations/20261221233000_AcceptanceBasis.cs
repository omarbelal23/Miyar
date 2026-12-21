using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The acceptance limit as a percentage of full scale, and the basis each measurement point was
    /// judged on. The register's "% FS" column carries no figure, so the figure is a decision the lab
    /// makes once per device; the certificate prints the percentage and the number it produced.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221233000_AcceptanceBasis")]
    public partial class AcceptanceBasis : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AcceptancePercentFs",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AcceptancePercent",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AcceptancePercentFs", table: "Equipment");
            migrationBuilder.DropColumn(name: "AcceptancePercent", table: "InspectionReadings");
        }
    }
}
