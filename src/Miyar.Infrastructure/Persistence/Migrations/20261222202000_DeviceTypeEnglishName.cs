using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The English name of a device type. The register is written in Arabic and the certificate's
    /// fields are English; this is the column where the two meet, empty until the lab fills it.
    /// </summary>
    [DbContext(typeof(MiyarDbContext))]
    [Migration("20261222202000_DeviceTypeEnglishName")]
    public partial class DeviceTypeEnglishName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EnglishName",
                table: "DeviceTypeSettings",
                type: "TEXT",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnglishName",
                table: "DeviceTypeSettings");
        }
    }
}
