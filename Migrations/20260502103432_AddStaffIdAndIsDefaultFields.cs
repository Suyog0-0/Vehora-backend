using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehoraBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffIdAndIsDefaultFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Staff",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "StaffId",
                table: "Staff",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Customers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Staff");

            migrationBuilder.DropColumn(
                name: "StaffId",
                table: "Staff");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Customers");
        }
    }
}
