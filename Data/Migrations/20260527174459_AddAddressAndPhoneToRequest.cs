using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace time_banking.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressAndPhoneToRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "ServiceRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "ServiceRequests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "ServiceRequests");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "ServiceRequests");
        }
    }
}
