using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>The workshop a device belongs to, printed by the register and kept as text.</summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221165000_EquipmentWorkshop")]
    public partial class EquipmentWorkshop : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Workshop",
                table: "Equipment",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Workshop",
                table: "Equipment");
        }
    }
}
