using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddKpiRedAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "kpi_red_alerts",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    period = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    indicador_key = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ruta_id = table.Column<int>(type: "int", nullable: true),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    green = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    email_sent = table.Column<bool>(type: "bit", nullable: false),
                    email_detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kpi_red_alerts", x => x.id);
                    table.ForeignKey(
                        name: "fk_kpi_red_alerts_rutas_ruta_id",
                        column: x => x.ruta_id,
                        principalTable: "rutas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_kpi_red_alerts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kpi_red_alerts_period_period_start_indicador_key_ruta_id_user_id",
                table: "kpi_red_alerts",
                columns: new[] { "period", "period_start", "indicador_key", "ruta_id", "user_id" },
                unique: true,
                filter: "[ruta_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_kpi_red_alerts_ruta_id",
                table: "kpi_red_alerts",
                column: "ruta_id");

            migrationBuilder.CreateIndex(
                name: "ix_kpi_red_alerts_user_id",
                table: "kpi_red_alerts",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kpi_red_alerts");
        }
    }
}
