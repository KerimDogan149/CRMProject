using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRMProject.Migrations
{
    /// <inheritdoc />
    public partial class UpdateReminderModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Market",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "OnHold",
                table: "Reminders");

            migrationBuilder.RenameColumn(
                name: "PhotoPath",
                table: "Reminders",
                newName: "UpdatedAt");

            migrationBuilder.AddColumn<string>(
                name: "AppUserId",
                table: "Reminders",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_AppUserId",
                table: "Reminders",
                column: "AppUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reminders_AppUsers_AppUserId",
                table: "Reminders",
                column: "AppUserId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reminders_AppUsers_AppUserId",
                table: "Reminders");

            migrationBuilder.DropIndex(
                name: "IX_Reminders_AppUserId",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "AppUserId",
                table: "Reminders");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Reminders",
                newName: "PhotoPath");

            migrationBuilder.AddColumn<string>(
                name: "Market",
                table: "Reminders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OnHold",
                table: "Reminders",
                type: "TEXT",
                nullable: true);
        }
    }
}
