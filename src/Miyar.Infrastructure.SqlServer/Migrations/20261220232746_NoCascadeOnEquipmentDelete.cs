using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class NoCascadeOnEquipmentDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                schema: "miyar",
                table: "FaultReports");

            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                schema: "miyar",
                table: "Inspections");

            migrationBuilder.AddForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                schema: "miyar",
                table: "FaultReports",
                column: "EquipmentId",
                principalSchema: "miyar",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                schema: "miyar",
                table: "Inspections",
                column: "EquipmentId",
                principalSchema: "miyar",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                schema: "miyar",
                table: "FaultReports");

            migrationBuilder.DropForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                schema: "miyar",
                table: "Inspections");

            migrationBuilder.AddForeignKey(
                name: "FK_FaultReports_Equipment_EquipmentId",
                schema: "miyar",
                table: "FaultReports",
                column: "EquipmentId",
                principalSchema: "miyar",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Inspections_Equipment_EquipmentId",
                schema: "miyar",
                table: "Inspections",
                column: "EquipmentId",
                principalSchema: "miyar",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
