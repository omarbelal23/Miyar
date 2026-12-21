using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Many audit rows can belong to one act (a migration, a bulk import). The batch lets the trail
    /// show the act once and keep the rows behind it.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221201500_AuditBatch")]
    public partial class AuditBatch : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BatchId",
                table: "AuditEntries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BatchTitle",
                table: "AuditEntries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_BatchId",
                table: "AuditEntries",
                column: "BatchId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_AuditEntries_BatchId", table: "AuditEntries");
            migrationBuilder.DropColumn(name: "BatchId", table: "AuditEntries");
            migrationBuilder.DropColumn(name: "BatchTitle", table: "AuditEntries");
        }
    }
}
