using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace time_banking.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDisputes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisputeResolutionNote",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "DisputeResolvedAt",
                table: "ServiceRequests");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisputeResolutionNote",
                table: "ServiceRequests",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DisputeResolvedAt",
                table: "ServiceRequests",
                type: "datetime2",
                nullable: true);
        }
    }
}
