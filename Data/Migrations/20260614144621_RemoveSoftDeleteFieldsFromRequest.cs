using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace time_banking.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSoftDeleteFieldsFromRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRemoved",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "RemovedAt",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "RemovedReason",
                table: "ServiceRequests");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRemoved",
                table: "ServiceRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAt",
                table: "ServiceRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RemovedReason",
                table: "ServiceRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
