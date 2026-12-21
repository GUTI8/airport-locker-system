using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LockerSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lockers",
                columns: table => new
                {
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Size = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lockers", x => x.Number);
                });

            migrationBuilder.CreateTable(
                name: "rentals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LockerNumber = table.Column<int>(type: "integer", nullable: false),
                    Size = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AmountPaid = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PinHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FailedPinAttempts = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rentals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_rentals_lockers_LockerNumber",
                        column: x => x.LockerNumber,
                        principalTable: "lockers",
                        principalColumn: "Number",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "lockers",
                columns: new[] { "Number", "Size", "Status" },
                values: new object[,]
                {
                    { 101, "Oversize", "Available" },
                    { 102, "Oversize", "Available" },
                    { 103, "Oversize", "Available" },
                    { 104, "Oversize", "Available" },
                    { 105, "Oversize", "Available" },
                    { 106, "Oversize", "Available" },
                    { 107, "Oversize", "Available" },
                    { 108, "Oversize", "Available" },
                    { 201, "Large", "Available" },
                    { 202, "Medium", "Available" },
                    { 203, "Small", "Available" },
                    { 204, "Small", "Available" },
                    { 205, "Large", "Available" },
                    { 206, "Medium", "Available" },
                    { 207, "Small", "Available" },
                    { 208, "Small", "Available" },
                    { 209, "Large", "Available" },
                    { 210, "Medium", "Available" },
                    { 211, "Small", "Available" },
                    { 212, "Small", "Available" },
                    { 213, "Large", "Available" },
                    { 214, "Medium", "Available" },
                    { 215, "Small", "Available" },
                    { 216, "Small", "Available" },
                    { 217, "Large", "Available" },
                    { 218, "Medium", "Available" },
                    { 219, "Small", "Available" },
                    { 220, "Small", "Available" },
                    { 221, "Large", "Available" },
                    { 222, "Medium", "Available" },
                    { 223, "Small", "Available" },
                    { 224, "Small", "Available" },
                    { 225, "Large", "Available" },
                    { 226, "Medium", "Available" },
                    { 227, "Small", "Available" },
                    { 228, "Small", "Available" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_rentals_LockerNumber",
                table: "rentals",
                column: "LockerNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rentals");

            migrationBuilder.DropTable(
                name: "lockers");
        }
    }
}
