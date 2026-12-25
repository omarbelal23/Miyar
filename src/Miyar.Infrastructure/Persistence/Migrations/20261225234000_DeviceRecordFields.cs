using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The fields the laboratory's old system keeps on its البيانات الأساسية screen and this one did
    /// not: the second calibration place with its own week, year and last date, the supplier, the
    /// item class and the notes. Nullable throughout - the register leaves them empty and an empty
    /// field must stay empty rather than be filled with a plausible guess.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261225234000_DeviceRecordFields")]
    public partial class DeviceRecordFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var column in new[] { "CalibrationLocation2", "SupplierName", "ItemName", "Notes" })
            {
                migrationBuilder.AddColumn<string>(name: column, table: "Equipment", type: "TEXT", maxLength: 200, nullable: true);
            }

            foreach (var column in new[] { "CalibrationWeek", "CalibrationYear", "CalibrationWeek2", "CalibrationYear2" })
            {
                migrationBuilder.AddColumn<int>(name: column, table: "Equipment", type: "INTEGER", nullable: true);
            }

            migrationBuilder.AddColumn<DateTime>(
                name: "LastCalibrationDate2",
                table: "Equipment",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var column in new[] { "CalibrationLocation2", "SupplierName", "ItemName", "Notes" })
            {
                migrationBuilder.DropColumn(name: column, table: "Equipment");
            }

            foreach (var column in new[] { "CalibrationWeek", "CalibrationYear", "CalibrationWeek2", "CalibrationYear2" })
            {
                migrationBuilder.DropColumn(name: column, table: "Equipment");
            }

            migrationBuilder.DropColumn(name: "LastCalibrationDate2", table: "Equipment");
        }
    }
}
