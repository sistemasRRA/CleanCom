using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddTravelLegs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "travel_legs",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    provider = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    band = table.Column<int>(type: "int", nullable: false),
                    pair_key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    km = table.Column<double>(type: "float", nullable: false),
                    minutes = table.Column<int>(type: "int", nullable: false),
                    calculated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_travel_legs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_travel_legs_provider_band_pair_key",
                table: "travel_legs",
                columns: new[] { "provider", "band", "pair_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "travel_legs");
        }
    }
}
