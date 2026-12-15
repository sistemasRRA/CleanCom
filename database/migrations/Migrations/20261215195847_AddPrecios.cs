using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddPrecios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "icon",
                table: "lineas_servicio",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "lineas_servicio",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "precios",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    linea_servicio_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    unit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_precios", x => x.id);
                    table.ForeignKey(
                        name: "fk_precios_lineas_servicio_linea_servicio_id",
                        column: x => x.linea_servicio_id,
                        principalTable: "lineas_servicio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "lineas_servicio",
                keyColumn: "id",
                keyValue: 1,
                columns: new[] { "icon", "sort_order" },
                values: new object[] { null, 0 });

            migrationBuilder.UpdateData(
                table: "lineas_servicio",
                keyColumn: "id",
                keyValue: 2,
                columns: new[] { "icon", "sort_order" },
                values: new object[] { null, 0 });

            migrationBuilder.UpdateData(
                table: "lineas_servicio",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "icon", "sort_order" },
                values: new object[] { null, 0 });

            migrationBuilder.UpdateData(
                table: "lineas_servicio",
                keyColumn: "id",
                keyValue: 4,
                columns: new[] { "icon", "sort_order" },
                values: new object[] { null, 0 });

            migrationBuilder.UpdateData(
                table: "lineas_servicio",
                keyColumn: "id",
                keyValue: 5,
                columns: new[] { "icon", "sort_order" },
                values: new object[] { null, 0 });

            migrationBuilder.CreateIndex(
                name: "ix_precios_linea_servicio_id_sort_order",
                table: "precios",
                columns: new[] { "linea_servicio_id", "sort_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "precios");

            migrationBuilder.DropColumn(
                name: "icon",
                table: "lineas_servicio");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "lineas_servicio");
        }
    }
}
