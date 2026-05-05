using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehoraBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddVendorIdAndIsDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Vendors",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VendorId",
                table: "Vendors",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Vendors");

            migrationBuilder.DropColumn(
                name: "VendorId",
                table: "Vendors");
        }
    }
}
