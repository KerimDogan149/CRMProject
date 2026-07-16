using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRMProject.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTerminModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "Market",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "SalesmanTruck",
                table: "Termins");

            migrationBuilder.RenameColumn(
                name: "TerminBy",
                table: "Termins",
                newName: "UpdatedAt");

            migrationBuilder.AddColumn<string>(
                name: "AppUserId",
                table: "Termins",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SalesmanTruckId",
                table: "Termins",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Termins_AppUserId",
                table: "Termins",
                column: "AppUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Termins_SalesmanTruckId",
                table: "Termins",
                column: "SalesmanTruckId");

            migrationBuilder.AddForeignKey(
                name: "FK_Termins_AppUsers_AppUserId",
                table: "Termins",
                column: "AppUserId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Termins_SalesmanTrucks_SalesmanTruckId",
                table: "Termins",
                column: "SalesmanTruckId",
                principalTable: "SalesmanTrucks",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Termins_AppUsers_AppUserId",
                table: "Termins");

            migrationBuilder.DropForeignKey(
                name: "FK_Termins_SalesmanTrucks_SalesmanTruckId",
                table: "Termins");

            migrationBuilder.DropIndex(
                name: "IX_Termins_AppUserId",
                table: "Termins");

            migrationBuilder.DropIndex(
                name: "IX_Termins_SalesmanTruckId",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "AppUserId",
                table: "Termins");

            migrationBuilder.DropColumn(
                name: "SalesmanTruckId",
                table: "Termins");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                table: "Termins",
                newName: "TerminBy");

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Termins",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Termins",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Market",
                table: "Termins",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "Termins",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SalesmanTruck",
                table: "Termins",
                type: "TEXT",
                nullable: true);
        }
    }
}
