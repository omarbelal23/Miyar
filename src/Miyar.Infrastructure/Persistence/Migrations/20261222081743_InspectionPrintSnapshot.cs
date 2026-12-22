using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InspectionPrintSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AccuracyClassAtIssue",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PrintSnapshotAtUtc",
                table: "Inspections",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrintSnapshotJson",
                table: "Inspections",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccuracyClassAtIssue",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "PrintSnapshotAtUtc",
                table: "Inspections");

            migrationBuilder.DropColumn(
                name: "PrintSnapshotJson",
                table: "Inspections");
        }
    }
}
