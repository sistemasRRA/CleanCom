using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddParadaEstimatedArrival : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Point>(
                name: "en_camino_location",
                table: "paradas",
                type: "geography",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "estimated_arrival",
                table: "paradas",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "en_camino_location",
                table: "paradas");

            migrationBuilder.DropColumn(
                name: "estimated_arrival",
                table: "paradas");
        }
    }
}
