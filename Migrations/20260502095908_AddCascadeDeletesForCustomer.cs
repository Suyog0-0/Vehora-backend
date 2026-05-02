using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehoraBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddCascadeDeletesForCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRecords_Parts_PartId",
                table: "PurchaseRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRecords_Staff_StaffId",
                table: "PurchaseRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRecords_ServiceAppointments_ServiceAppointmentId",
                table: "ServiceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRecords_Staff_StaffId",
                table: "ServiceRecords");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRecords_Parts_PartId",
                table: "PurchaseRecords",
                column: "PartId",
                principalTable: "Parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRecords_Staff_StaffId",
                table: "PurchaseRecords",
                column: "StaffId",
                principalTable: "Staff",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRecords_ServiceAppointments_ServiceAppointmentId",
                table: "ServiceRecords",
                column: "ServiceAppointmentId",
                principalTable: "ServiceAppointments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRecords_Staff_StaffId",
                table: "ServiceRecords",
                column: "StaffId",
                principalTable: "Staff",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRecords_Parts_PartId",
                table: "PurchaseRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseRecords_Staff_StaffId",
                table: "PurchaseRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRecords_ServiceAppointments_ServiceAppointmentId",
                table: "ServiceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceRecords_Staff_StaffId",
                table: "ServiceRecords");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRecords_Parts_PartId",
                table: "PurchaseRecords",
                column: "PartId",
                principalTable: "Parts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseRecords_Staff_StaffId",
                table: "PurchaseRecords",
                column: "StaffId",
                principalTable: "Staff",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SalesInvoices_Customers_CustomerId",
                table: "SalesInvoices",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRecords_ServiceAppointments_ServiceAppointmentId",
                table: "ServiceRecords",
                column: "ServiceAppointmentId",
                principalTable: "ServiceAppointments",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceRecords_Staff_StaffId",
                table: "ServiceRecords",
                column: "StaffId",
                principalTable: "Staff",
                principalColumn: "Id");
        }
    }
}
