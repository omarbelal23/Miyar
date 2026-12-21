using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Miyar.Infrastructure.Persistence;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>A recorded reason when a pass was given while a measurement point was outside its limit.</summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261221204500_InspectionOverride")]
    public partial class InspectionOverride : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OverrideReason",
                table: "Inspections",
                type: "TEXT",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "OverrideReason", table: "Inspections");
        }
    }
}
