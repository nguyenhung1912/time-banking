using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace time_banking.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 6);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "IconName", "IsActive", "Name" },
                values: new object[,]
                {
                    { 1, "Academic support and mentoring.", "graduation-cap", true, "Tutoring" },
                    { 2, "Basic home maintenance and repair help.", "hammer", true, "Home Repair" },
                    { 3, "Device, software, and online setup assistance.", "laptop", true, "Technology Help" },
                    { 4, "Companionship and light support for seniors.", "heart-handshake", true, "Elder Support" },
                    { 5, "Conversation and language learning exchange.", "languages", true, "Language Practice" },
                    { 6, "Local errands and practical day-to-day help.", "shopping-bag", true, "Errands" }
                });
        }
    }
}
