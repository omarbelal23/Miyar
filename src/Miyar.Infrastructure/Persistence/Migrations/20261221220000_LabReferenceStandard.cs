using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// A lab traces every calibration it issues to one reference standard, so the standard lives on
    /// the lab and is entered once. A single device can override it when one job used a different one.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221220000_LabReferenceStandard")]
    public partial class LabReferenceStandard : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardName",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardCertificate",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReferenceStandardDueAtUtc",
                table: "Departments",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardName",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceStandardCertificate",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReferenceStandardDueAtUtc",
                table: "Equipment",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ReferenceStandardName", table: "Departments");
            migrationBuilder.DropColumn(name: "ReferenceStandardCertificate", table: "Departments");
            migrationBuilder.DropColumn(name: "ReferenceStandardDueAtUtc", table: "Departments");
            migrationBuilder.DropColumn(name: "ReferenceStandardName", table: "Equipment");
            migrationBuilder.DropColumn(name: "ReferenceStandardCertificate", table: "Equipment");
            migrationBuilder.DropColumn(name: "ReferenceStandardDueAtUtc", table: "Equipment");
        }
    }
}
