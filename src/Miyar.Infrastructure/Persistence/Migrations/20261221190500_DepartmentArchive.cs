using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// A department can be archived: kept, hidden from every list it was chosen from, and restorable.
    /// Nothing is deleted, because the audit trail and old certificates still name it.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221190500_DepartmentArchive")]
    public partial class DepartmentArchive : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Departments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAtUtc",
                table: "Departments",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsArchived", table: "Departments");
            migrationBuilder.DropColumn(name: "ArchivedAtUtc", table: "Departments");
        }
    }
}
