using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlServer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "miyar");

            migrationBuilder.CreateTable(
                name: "AppSettings",
                schema: "miyar",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    UserEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Entity = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NameAr = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Equipment",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Label = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PartNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    DeviceCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ResponsibleName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ResponsibleRegisterNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    RangeFrom = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    RangeTo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AcceptanceCriteria = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IntervalMonths = table.Column<int>(type: "int", nullable: true),
                    DueMonth = table.Column<int>(type: "int", nullable: true),
                    DueYear = table.Column<int>(type: "int", nullable: true),
                    CentreCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ClassificationCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DeviceType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ActivityCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    RankCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CalibrationLocation = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PlanWeek = table.Column<int>(type: "int", nullable: true),
                    PlanYear = table.Column<int>(type: "int", nullable: true),
                    LastCalibrationDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastReportDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurchaseDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ServiceStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RepairState = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    RepairCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CalibratingEngineer = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    SourcePage = table.Column<int>(type: "int", nullable: true),
                    SourceRow = table.Column<int>(type: "int", nullable: true),
                    HasDuplicateCode = table.Column<bool>(type: "bit", nullable: false),
                    Range = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Accuracy = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    QrToken = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    CalibrationIntervalDays = table.Column<int>(type: "int", nullable: false),
                    LastCalibratedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsOutOfService = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipment_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "miyar",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastLoginAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Users_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "miyar",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FaultReports",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    ReportedByUserId = table.Column<int>(type: "int", nullable: false),
                    ReportedByName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ReportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedByUserId = table.Column<int>(type: "int", nullable: true),
                    ClosedByName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaultReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FaultReports_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "miyar",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaultReports_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "miyar",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FaultReports_Users_ClosedByUserId",
                        column: x => x.ClosedByUserId,
                        principalSchema: "miyar",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaultReports_Users_ReportedByUserId",
                        column: x => x.ReportedByUserId,
                        principalSchema: "miyar",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inspections",
                schema: "miyar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    InspectorUserId = table.Column<int>(type: "int", nullable: false),
                    InspectorName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    InspectedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    ValidityDays = table.Column<int>(type: "int", nullable: false),
                    NextDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CertificateNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DeviceWasOutOfService = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inspections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Inspections_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalSchema: "miyar",
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Inspections_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "miyar",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Inspections_Users_InspectorUserId",
                        column: x => x.InspectorUserId,
                        principalSchema: "miyar",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_AtUtc",
                schema: "miyar",
                table: "AuditEntries",
                column: "AtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntries_Entity_EntityId",
                schema: "miyar",
                table: "AuditEntries",
                columns: new[] { "Entity", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Code",
                schema: "miyar",
                table: "Departments",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_DepartmentId_NextDueAtUtc",
                schema: "miyar",
                table: "Equipment",
                columns: new[] { "DepartmentId", "NextDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_DeviceCode",
                schema: "miyar",
                table: "Equipment",
                column: "DeviceCode");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Label",
                schema: "miyar",
                table: "Equipment",
                column: "Label",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_QrToken",
                schema: "miyar",
                table: "Equipment",
                column: "QrToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FaultReports_ClosedByUserId",
                schema: "miyar",
                table: "FaultReports",
                column: "ClosedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FaultReports_DepartmentId_IsClosed_ReportedAtUtc",
                schema: "miyar",
                table: "FaultReports",
                columns: new[] { "DepartmentId", "IsClosed", "ReportedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FaultReports_EquipmentId",
                schema: "miyar",
                table: "FaultReports",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FaultReports_ReportedByUserId",
                schema: "miyar",
                table: "FaultReports",
                column: "ReportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_CertificateNumber",
                schema: "miyar",
                table: "Inspections",
                column: "CertificateNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_DepartmentId_InspectedAtUtc",
                schema: "miyar",
                table: "Inspections",
                columns: new[] { "DepartmentId", "InspectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_EquipmentId_InspectedAtUtc",
                schema: "miyar",
                table: "Inspections",
                columns: new[] { "EquipmentId", "InspectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Inspections_InspectorUserId",
                schema: "miyar",
                table: "Inspections",
                column: "InspectorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentId",
                schema: "miyar",
                table: "Users",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                schema: "miyar",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppSettings",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "AuditEntries",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "FaultReports",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "Inspections",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "Equipment",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "miyar");

            migrationBuilder.DropTable(
                name: "Departments",
                schema: "miyar");
        }
    }
}
