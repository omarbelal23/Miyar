using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RealRegisterFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Equipment_SerialNumber",
                table: "Equipment");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                table: "Equipment",
                type: "TEXT",
                maxLength: 80,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "PartNumber",
                table: "Equipment",
                type: "TEXT",
                maxLength: 80,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 80);

            migrationBuilder.AddColumn<string>(
                name: "AcceptanceCriteria",
                table: "Equipment",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActivityCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalibratingEngineer",
                table: "Equipment",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalibrationLocation",
                table: "Equipment",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CentreCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClassificationCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeviceCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeviceType",
                table: "Equipment",
                type: "TEXT",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DueMonth",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DueYear",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasDuplicateCode",
                table: "Equipment",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "IntervalMonths",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastCalibrationDate",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastReportDate",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanWeek",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanYear",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PurchaseDate",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RangeFrom",
                table: "Equipment",
                type: "TEXT",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RangeTo",
                table: "Equipment",
                type: "TEXT",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RankCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepairCode",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepairState",
                table: "Equipment",
                type: "TEXT",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Resolution",
                table: "Equipment",
                type: "TEXT",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsibleName",
                table: "Equipment",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsibleRegisterNumber",
                table: "Equipment",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ServiceStartDate",
                table: "Equipment",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourcePage",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceRow",
                table: "Equipment",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Equipment",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_DeviceCode",
                table: "Equipment",
                column: "DeviceCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Equipment_DeviceCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "AcceptanceCriteria",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ActivityCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "CalibratingEngineer",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "CalibrationLocation",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "CentreCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ClassificationCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DeviceCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DeviceType",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DueMonth",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "DueYear",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "HasDuplicateCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "IntervalMonths",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "LastCalibrationDate",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "LastReportDate",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "PlanWeek",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "PlanYear",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "PurchaseDate",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "RangeFrom",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "RangeTo",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "RankCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "RepairCode",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "RepairState",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "Resolution",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ResponsibleName",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ResponsibleRegisterNumber",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ServiceStartDate",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "SourcePage",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "SourceRow",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Equipment");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                table: "Equipment",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 80,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartNumber",
                table: "Equipment",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 80,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_SerialNumber",
                table: "Equipment",
                column: "SerialNumber",
                unique: true);
        }
    }
}
