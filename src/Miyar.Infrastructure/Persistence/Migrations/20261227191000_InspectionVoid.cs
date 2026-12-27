using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Cancellation on a certificate. A numbered certificate is never deleted and its number is
    /// never reissued: the row stays, carrying when it was cancelled, who cancelled it and why.
    /// The columns are nullable throughout, so every existing certificate is simply not cancelled.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261227191000_InspectionVoid")]
    public partial class InspectionVoid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(name: "VoidedAtUtc", table: "Inspections", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<int>(name: "VoidedByUserId", table: "Inspections", type: "INTEGER", nullable: true);
            migrationBuilder.AddColumn<string>(name: "VoidedByName", table: "Inspections", type: "TEXT", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>(name: "VoidReason", table: "Inspections", type: "TEXT", maxLength: 500, nullable: true);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "VoidReason", table: "Inspections");
            migrationBuilder.DropColumn(name: "VoidedByName", table: "Inspections");
            migrationBuilder.DropColumn(name: "VoidedByUserId", table: "Inspections");
            migrationBuilder.DropColumn(name: "VoidedAtUtc", table: "Inspections");
        }
    }
}
