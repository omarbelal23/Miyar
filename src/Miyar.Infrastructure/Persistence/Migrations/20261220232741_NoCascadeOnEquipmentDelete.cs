using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoCascadeOnEquipmentDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                table: "FaultReports");

            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                table: "Inspections");

            migrationBuilder.AddForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                table: "FaultReports",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                table: "Inspections",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                table: "FaultReports");

            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                table: "Inspections");

            migrationBuilder.AddForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                table: "FaultReports",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                table: "Inspections",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
