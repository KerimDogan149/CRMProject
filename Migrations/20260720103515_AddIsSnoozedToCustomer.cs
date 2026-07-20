using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CRMProject.Migrations
{
    /// <inheritdoc />
    public partial class AddIsSnoozedToCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSnoozed",
                table: "Customers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSnoozed",
                table: "Customers");
        }
    }
}
