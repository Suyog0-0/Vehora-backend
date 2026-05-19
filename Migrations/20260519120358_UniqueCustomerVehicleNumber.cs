using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehoraBackend.Migrations
{
    /// <inheritdoc />
    public partial class UniqueCustomerVehicleNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "Customers"
                SET "VehicleNumber" = upper(regexp_replace(btrim("VehicleNumber"), '\s+', ' ', 'g'))
                """);

            migrationBuilder.Sql("""
                WITH duplicate_customers AS (
                    SELECT "Id",
                           "VehicleNumber",
                           row_number() OVER (PARTITION BY "VehicleNumber" ORDER BY "Id") AS duplicate_rank
                    FROM "Customers"
                )
                UPDATE "Customers" c
                SET "VehicleNumber" = c."VehicleNumber" || ' DUP ' || c."Id"
                FROM duplicate_customers d
                WHERE c."Id" = d."Id"
                  AND d.duplicate_rank > 1
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_VehicleNumber",
                table: "Customers",
                column: "VehicleNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Customers_VehicleNumber",
                table: "Customers");
        }
    }
}
