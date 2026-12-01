using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParkingApp.Models.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Sessions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlateNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    SpotNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    EntryTimeUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExitTimeUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_ExitTimeUtc",
                table: "Sessions",
                column: "ExitTimeUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_PlateNumber",
                table: "Sessions",
                column: "PlateNumber",
                unique: true,
                filter: "\"ExitTimeUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_SpotNumber",
                table: "Sessions",
                column: "SpotNumber",
                unique: true,
                filter: "\"ExitTimeUtc\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Sessions");
        }
    }
}
