using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRMProject.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTerminOtherLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CustomAddress",
                table: "Termins",
                newName: "OtherZipCode");

            migrationBuilder.AddColumn<string>(
                name: "OtherAddress",
                table: "Termins",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherCity",
                table: "Termins",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherState",
                table: "Termins",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OtherAddress",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "OtherCity",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "OtherState",
                table: "Termins");

            migrationBuilder.RenameColumn(
                name: "OtherZipCode",
                table: "Termins",
                newName: "CustomAddress");
        }
    }
}
