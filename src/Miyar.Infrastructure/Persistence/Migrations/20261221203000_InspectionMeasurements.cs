using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// What an auditor reads on a certificate: the reference standard and its traceability, the
    /// procedure, the conditions, the uncertainty and its coverage factor, the decision rule, the
    /// approver, and the measurement points themselves.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221203000_InspectionMeasurements")]
    public partial class InspectionMeasurements : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "ReferenceStandardName", table: "Inspections", type: "TEXT", maxLength: 160, nullable: true);
            migrationBuilder.AddColumn<string>(name: "ReferenceStandardCertificate", table: "Inspections", type: "TEXT", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ReferenceStandardDueAtUtc", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ProcedureRef", table: "Inspections", type: "TEXT", maxLength: 120, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "TemperatureC", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "HumidityPercent", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "UncertaintyValue", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "UncertaintyUnit", table: "Inspections", type: "TEXT", maxLength: 20, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "CoverageFactor", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "DecisionRule", table: "Inspections", type: "TEXT", maxLength: 400, nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovedByName", table: "Inspections", type: "TEXT", maxLength: 160, nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ApprovedAtUtc", table: "Inspections", type: "TEXT", nullable: true);

            migrationBuilder.CreateTable(
                name: "InspectionReadings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    InspectionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Position = table.Column<int>(type: "INTEGER", nullable: false),
                    Point = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    ReferenceValue = table.Column<decimal>(type: "TEXT", nullable: true),
                    MeasuredValue = table.Column<decimal>(type: "TEXT", nullable: true),
                    ErrorValue = table.Column<decimal>(type: "TEXT", nullable: true),
                    Tolerance = table.Column<decimal>(type: "TEXT", nullable: true),
                    Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Passed = table.Column<bool>(type: "INTEGER", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionReadings", x => x.Id);
                    table.ForeignKey("FK_InspectionReadings_Inspections_InspectionId", x => x.InspectionId, "Inspections", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(name: "IX_InspectionReadings_InspectionId", table: "InspectionReadings", column: "InspectionId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "InspectionReadings");

            foreach (var column in new[]
                     {
                         "ReferenceStandardName", "ReferenceStandardCertificate", "ReferenceStandardDueAtUtc",
                         "ProcedureRef", "TemperatureC", "HumidityPercent", "UncertaintyValue", "UncertaintyUnit",
                         "CoverageFactor", "DecisionRule", "ApprovedByName", "ApprovedAtUtc"
                     })
            {
                migrationBuilder.DropColumn(name: column, table: "Inspections");
            }
        }
    }
}
