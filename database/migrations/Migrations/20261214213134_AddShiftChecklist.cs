using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftChecklist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "checklist_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    hint = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    requires_photo = table.Column<bool>(type: "bit", nullable: false),
                    camera = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    at_start = table.Column<bool>(type: "bit", nullable: false),
                    at_end = table.Column<bool>(type: "bit", nullable: false),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_checklist_items", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "shift_checklist_alerts",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ruta_dia_id = table.Column<int>(type: "int", nullable: false),
                    moment = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    recipients = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    email_sent = table.Column<bool>(type: "bit", nullable: false),
                    email_detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_checklist_alerts", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_checklist_alerts_ruta_dias_ruta_dia_id",
                        column: x => x.ruta_dia_id,
                        principalTable: "ruta_dias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shift_checklist_answers",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ruta_dia_id = table.Column<int>(type: "int", nullable: false),
                    moment = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    checklist_item_id = table.Column<int>(type: "int", nullable: false),
                    item_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    requires_photo = table.Column<bool>(type: "bit", nullable: false),
                    result = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    photo_path = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    photo_content_type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    photo_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    photo_local_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_checklist_answers", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_checklist_answers_checklist_items_checklist_item_id",
                        column: x => x.checklist_item_id,
                        principalTable: "checklist_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_checklist_answers_ruta_dias_ruta_dia_id",
                        column: x => x.ruta_dia_id,
                        principalTable: "ruta_dias",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "checklist_items",
                columns: new[] { "id", "active", "at_end", "at_start", "camera", "created_at", "created_by", "hint", "modified_at", "modified_by", "name", "requires_photo", "sort_order" },
                values: new object[,]
                {
                    { 1, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Que se lea el kilometraje", null, null, "Tablero: kilometraje", true, 10 },
                    { 2, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, null, "Tablero: nivel de gasolina", true, 20 },
                    { 3, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Luces de aviso encendidas", null, null, "Testigos del tablero", true, 30 },
                    { 4, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Asientos, palanca y limpieza", null, null, "Estado de la cabina", true, 40 },
                    { 5, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Vacía", null, null, "Estado de la caja", true, 50 },
                    { 6, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Con las placas visibles", null, null, "Frente del vehículo", true, 60 },
                    { 7, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, null, "Costado derecho", true, 70 },
                    { 8, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, null, "Costado izquierdo", true, 80 },
                    { 9, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Con la placa visible", null, null, "Trasero del vehículo", true, 90 },
                    { 10, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, null, "Estado de las llantas", true, 100 },
                    { 11, true, true, true, "Trasera", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Golpes, rayones o fallas nuevas", null, null, "Reporte de desperfectos", true, 110 },
                    { 12, true, true, true, "Frontal", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Uniforme visible y presentable", null, null, "Selfie con uniforme", true, 120 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_checklist_items_name",
                table: "checklist_items",
                column: "name",
                unique: true,
                filter: "[active] = 1");

            migrationBuilder.CreateIndex(
                name: "ix_shift_checklist_alerts_ruta_dia_id_moment",
                table: "shift_checklist_alerts",
                columns: new[] { "ruta_dia_id", "moment" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_shift_checklist_answers_checklist_item_id",
                table: "shift_checklist_answers",
                column: "checklist_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_checklist_answers_ruta_dia_id_moment_checklist_item_id",
                table: "shift_checklist_answers",
                columns: new[] { "ruta_dia_id", "moment", "checklist_item_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shift_checklist_alerts");

            migrationBuilder.DropTable(
                name: "shift_checklist_answers");

            migrationBuilder.DropTable(
                name: "checklist_items");
        }
    }
}
