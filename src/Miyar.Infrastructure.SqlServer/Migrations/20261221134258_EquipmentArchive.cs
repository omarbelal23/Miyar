using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class EquipmentArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                schema: "miyar",
                table: "Equipment",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_IsArchived",
                schema: "miyar",
                table: "Equipment",
                column: "IsArchived");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Equipment_IsArchived",
                schema: "miyar",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                schema: "miyar",
                table: "Equipment");
        }
    }
}
