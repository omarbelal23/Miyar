using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReferenceStandardRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReferenceStandardId",
                table: "Departments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReferenceStandards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    ModelType = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    SerialNumber = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    Range = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    Resolution = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    Uncertainty = table.Column<decimal>(type: "TEXT", precision: 18, scale: 6, nullable: true),
                    UncertaintyUnit = table.Column<string>(type: "TEXT", maxLength: 40, nullable: true),
                    CertificateNumber = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    CertificateIssuedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CertificateDueAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CalibratedBy = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CalibratorAccreditation = table.Column<string>(type: "TEXT", maxLength: 120, nullable: true),
                    EquipmentId = table.Column<int>(type: "INTEGER", nullable: true),
                    DepartmentId = table.Column<int>(type: "INTEGER", nullable: true),
                    IsArchived = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferenceStandards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferenceStandards_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ReferenceStandards_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Departments_ReferenceStandardId",
                table: "Departments",
                column: "ReferenceStandardId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceStandards_DepartmentId",
                table: "ReferenceStandards",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceStandards_EquipmentId",
                table: "ReferenceStandards",
                column: "EquipmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Departments_ReferenceStandards_ReferenceStandardId",
                table: "Departments",
                column: "ReferenceStandardId",
                principalTable: "ReferenceStandards",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Departments_ReferenceStandards_ReferenceStandardId",
                table: "Departments");

            migrationBuilder.DropTable(
                name: "ReferenceStandards");

            migrationBuilder.DropIndex(
                name: "IX_Departments_ReferenceStandardId",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ReferenceStandardId",
                table: "Departments");
        }
    }
}
