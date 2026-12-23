using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The reference standard's second reading at a point. His accredited results sheet prints M1
    /// and M2 and takes their mean; the form recorded only one of them.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261223043000_ReferenceReadingM2")]
    public partial class ReferenceReadingM2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "StandardValue2",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StandardValue2",
                table: "InspectionReadings");
        }
    }
}
