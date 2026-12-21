using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class UserProfileAndComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "miyar",
                table: "Users",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HireYear",
                schema: "miyar",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EmployeeComplaints",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ReportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportedByUserId = table.Column<int>(type: "int", nullable: true),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeComplaints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeComplaints_Users_ReportedByUserId",
                        column: x => x.ReportedByUserId,
                        principalSchema: "miyar",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeComplaints_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "miyar",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeComplaints_ReportedByUserId",
                schema: "miyar",
                table: "EmployeeComplaints",
                column: "ReportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeComplaints_UserId_ReportedAtUtc",
                schema: "miyar",
                table: "EmployeeComplaints",
                columns: new[] { "UserId", "ReportedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeComplaints",
                schema: "miyar");

            migrationBuilder.DropColumn(
                name: "Address",
                schema: "miyar",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "HireYear",
                schema: "miyar",
                table: "Users");
        }
    }
}
