using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddSucursalHandoffs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sucursal_handoff_photos",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    ruta_dia_id = table.Column<int>(type: "int", nullable: false),
                    pedido_id = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    file_path = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    content_type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    taken_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    location = table.Column<Point>(type: "geography", nullable: true),
                    local_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sucursal_handoff_photos", x => x.id);
                    table.ForeignKey(
                        name: "fk_sucursal_handoff_photos_pedidos_pedido_id",
                        column: x => x.pedido_id,
                        principalTable: "pedidos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sucursal_handoff_photos_ruta_dias_ruta_dia_id",
                        column: x => x.ruta_dia_id,
                        principalTable: "ruta_dias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sucursal_handoffs",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    ruta_dia_id = table.Column<int>(type: "int", nullable: false),
                    pedido_id = table.Column<int>(type: "int", nullable: false),
                    kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    lugar_id = table.Column<int>(type: "int", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    location = table.Column<Point>(type: "geography", nullable: true),
                    distance_meters = table.Column<int>(type: "int", nullable: true),
                    notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    local_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sucursal_handoffs", x => x.id);
                    table.ForeignKey(
                        name: "fk_sucursal_handoffs_lugares_lugar_id",
                        column: x => x.lugar_id,
                        principalTable: "lugares",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sucursal_handoffs_pedidos_pedido_id",
                        column: x => x.pedido_id,
                        principalTable: "pedidos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sucursal_handoffs_ruta_dias_ruta_dia_id",
                        column: x => x.ruta_dia_id,
                        principalTable: "ruta_dias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoff_photos_local_id",
                table: "sucursal_handoff_photos",
                column: "local_id",
                unique: true,
                filter: "[local_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoff_photos_pedido_id",
                table: "sucursal_handoff_photos",
                column: "pedido_id");

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoff_photos_ruta_dia_id_pedido_id_kind",
                table: "sucursal_handoff_photos",
                columns: new[] { "ruta_dia_id", "pedido_id", "kind" });

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoffs_local_id",
                table: "sucursal_handoffs",
                column: "local_id",
                unique: true,
                filter: "[local_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoffs_lugar_id",
                table: "sucursal_handoffs",
                column: "lugar_id");

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoffs_pedido_id",
                table: "sucursal_handoffs",
                column: "pedido_id");

            migrationBuilder.CreateIndex(
                name: "ix_sucursal_handoffs_ruta_dia_id_pedido_id_kind",
                table: "sucursal_handoffs",
                columns: new[] { "ruta_dia_id", "pedido_id", "kind" },
                unique: true,
                filter: "[active] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sucursal_handoff_photos");

            migrationBuilder.DropTable(
                name: "sucursal_handoffs");
        }
    }
}
