using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CertificateFormSwitches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RequiresEnvironmentPair",
                table: "CertificateTemplates",
                newName: "EnvironmentMode");

            migrationBuilder.CreateTable(
                name: "CertificateTemplateSignature",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CertificateTemplateId = table.Column<int>(type: "INTEGER", nullable: false),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Position = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                    IsRequired = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateTemplateSignature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificateTemplateSignature_CertificateTemplates_CertificateTemplateId",
                        column: x => x.CertificateTemplateId,
                        principalTable: "CertificateTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "CertificateTemplates",
                columns: new[] { "Id", "AccreditationBody", "AccreditationNumber", "Code", "CreatedAtUtc", "DefaultProcedure", "EnvironmentMode", "FooterText", "IsActive", "Name", "RequiresDrift", "RequiresTwoRuns", "RequiresUncertaintyBudget", "SignatureSlots", "ToleranceBasis", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, "EGAC", "040513/1", "F/AD.P/11/03", new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), "Tech.P/17", 2, "This certificate is issued in accordance with the requirements of the Egyptian Accreditation Council (EGAC). It provides traceability of measurement to recognised national standards and to units of measurement realised at the national laboratories. This certificate may not be reproduced other than in full, except with the prior written approval of the issuing laboratory.", true, "شهادة معايرة معتمدة (EGAC)", true, true, true, 3, "accuracy_class_fs", null },
                    { 2, "ISO 17025", null, "F/AD.P/11/01", new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), "Tech.P/20", 1, "This certificate is issued in accordance with the requirements of ISO 17025. It provides traceability of measurement to recognised national standards and to units of measurement realised at the national laboratories. This certificate may not be reproduced other than in full, except with the prior written approval of the issuing laboratory.", true, "شهادة معايرة غير معتمدة (ISO 17025)", false, false, false, 2, "accuracy_class_fs", null },
                    { 3, null, null, "N/523/4-A", new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), null, 1, null, true, "شهادة معايرة داخلية", false, false, false, 1, "none", null }
                });

            migrationBuilder.InsertData(
                table: "CertificateTemplateSignature",
                columns: new[] { "Id", "CertificateTemplateId", "CreatedAtUtc", "IsRequired", "Position", "Role", "Slot", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Technician", "Calibrated by", 1, null },
                    { 2, 1, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Section Head", "Reviewed by", 2, null },
                    { 3, 1, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Technical Manager", "Approved by", 3, null },
                    { 4, 2, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Technician", "Calibrated by", 1, null },
                    { 5, 2, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Section Head", "Approved by", 2, null },
                    { 6, 3, new DateTime(2026, 12, 21, 0, 0, 0, 0, DateTimeKind.Utc), true, "Lab Technician", "Calibrated by", 1, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplates_Code",
                table: "CertificateTemplates",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplateSignature_CertificateTemplateId",
                table: "CertificateTemplateSignature",
                column: "CertificateTemplateId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CertificateTemplateSignature");

            migrationBuilder.DropIndex(
                name: "IX_CertificateTemplates_Code",
                table: "CertificateTemplates");

            migrationBuilder.DeleteData(
                table: "CertificateTemplates",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "CertificateTemplates",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "CertificateTemplates",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.RenameColumn(
                name: "EnvironmentMode",
                table: "CertificateTemplates",
                newName: "RequiresEnvironmentPair");
        }
    }
}
