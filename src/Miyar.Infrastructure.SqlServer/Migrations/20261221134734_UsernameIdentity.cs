using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Miyar.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class UsernameIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                schema: "miyar",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "miyar",
                table: "Users",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "Username",
                schema: "miyar",
                table: "Users",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                schema: "miyar",
                table: "Users",
                column: "Email",
                unique: true,
                filter: "[Email] IS NOT NULL");

            // Existing accounts keep signing in exactly as before: their username becomes their
            // current email address. New accounts are created with a username and no email at all.
            migrationBuilder.Sql("UPDATE [miyar].[Users] SET [Username] = LOWER([Email]) WHERE [Email] IS NOT NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                schema: "miyar",
                table: "Users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                schema: "miyar",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Username",
                schema: "miyar",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Username",
                schema: "miyar",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "miyar",
                table: "Users",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                schema: "miyar",
                table: "Users",
                column: "Email",
                unique: true);
        }
    }
}
