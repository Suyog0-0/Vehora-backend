using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehoraBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailSentToSalesInvoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmailSent",
                table: "SalesInvoices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailSentAt",
                table: "SalesInvoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailSentTo",
                table: "SalesInvoices",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailSent",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "EmailSentAt",
                table: "SalesInvoices");

            migrationBuilder.DropColumn(
                name: "EmailSentTo",
                table: "SalesInvoices");
        }
    }
}
