using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParkingApp.Models.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionCountry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Sessions",
                type: "TEXT",
                maxLength: 60,
                nullable: false,
                defaultValue: "Unknown");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Country",
                table: "Sessions");
        }
    }
}
