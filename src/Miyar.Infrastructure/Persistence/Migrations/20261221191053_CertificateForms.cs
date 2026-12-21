using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CertificateForms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CertificateTemplateCode",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CertificateTemplateId",
                table: "Inspections",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreviousCertificateDateUtc",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousCertificateNumber",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousInspectionId",
                table: "Inspections",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReferenceZeroDeviation",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TemperatureEndC",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TemperatureStartC",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ZeroAfterThirdRun",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ZeroBeforeM1",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ZeroBeforeM2",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DriftValue",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HysteresisValue",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MeanValue",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MeasuredValue2",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StandardValue",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyCombined",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyExpanded",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyHead",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyHysteresis",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyStd",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyStdDrift",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyStdError",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyStdResolution",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyTemperature",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyUutResolution",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UncertaintyZeroDeviation",
                table: "InspectionReadings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Manufacture",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModelType",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionValue",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Faxes",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardDescription",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardResolution",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardSerial",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardType",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReferenceStandardUncertainty",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardUncertaintyUnit",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telephones",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CertificateTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    AccreditationBody = table.Column<string>(type: "TEXT", nullable: true),
                    AccreditationNumber = table.Column<string>(type: "TEXT", nullable: true),
                    FooterText = table.Column<string>(type: "TEXT", nullable: true),
                    DefaultProcedure = table.Column<string>(type: "TEXT", nullable: true),
                    SignatureSlots = table.Column<int>(type: "INTEGER", nullable: false),
                    RequiresTwoRuns = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresDrift = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresUncertaintyBudget = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresEnvironmentPair = table.Column<bool>(type: "INTEGER", nullable: false),
                    ToleranceBasis = table.Column<string>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InspectionSignatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    InspectionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    Role = table.Column<string>(type: "TEXT", nullable: false),
                    Position = table.Column<string>(type: "TEXT", nullable: true),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionSignatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InspectionSignatures_Inspections_InspectionId",
                        column: x => x.InspectionId,
                        principalTable: "Inspections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_CertificateTemplateId",
                table: "Inspections",
                column: "CertificateTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionSignatures_InspectionId",
                table: "InspectionSignatures",
                column: "InspectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_CertificateTemplates_CertificateTemplateId",
                table: "Inspections",
                column: "CertificateTemplateId",
                principalTable: "CertificateTemplates",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_CertificateTemplates_CertificateTemplateId",
                table: "Inspections");

            migrationBuilder.DropTable(
                name: "CertificateTemplates");

            migrationBuilder.DropTable(
                name: "InspectionSignatures");

            migrationBuilder.DropIndex(
                name: "IX_Inspections_CertificateTemplateId",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "CertificateTemplateCode",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "CertificateTemplateId",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "PreviousCertificateDateUtc",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "PreviousCertificateNumber",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "PreviousInspectionId",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "ReferenceZeroDeviation",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "TemperatureEndC",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "TemperatureStartC",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "ZeroAfterThirdRun",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "ZeroBeforeM1",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "ZeroBeforeM2",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "DriftValue",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "HysteresisValue",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "MeanValue",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "MeasuredValue2",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "StandardValue",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyCombined",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyExpanded",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyHead",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyHysteresis",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyStd",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyStdDrift",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyStdError",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyStdResolution",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyTemperature",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyUutResolution",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "UncertaintyZeroDeviation",
                table: "InspectionReadings");

            migrationBuilder.DropColumn(
                name: "Manufacture",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ModelType",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ResolutionValue",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "Faxes",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardDescription",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardResolution",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardSerial",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardType",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardUncertainty",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardUncertaintyUnit",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "Telephones",
                table: "Departments");
        }
    }
}
