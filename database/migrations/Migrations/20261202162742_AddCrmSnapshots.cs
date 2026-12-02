using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "crm_snapshots",
                columns: table => new
                {
                    invitado_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    why = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    service_count = table.Column<int>(type: "int", nullable: false),
                    frequency_days = table.Column<int>(type: "int", nullable: true),
                    last_service = table.Column<DateOnly>(type: "date", nullable: true),
                    le_toca_date = table.Column<DateOnly>(type: "date", nullable: true),
                    suggested_visit = table.Column<DateOnly>(type: "date", nullable: true),
                    next_recoleccion = table.Column<DateOnly>(type: "date", nullable: true),
                    ruta_id = table.Column<int>(type: "int", nullable: true),
                    ruta_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    zona_code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    neighborhood = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    visit_days = table.Column<int>(type: "int", nullable: false),
                    evaluated_on = table.Column<DateOnly>(type: "date", nullable: false),
                    evaluated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_crm_snapshots", x => x.invitado_id);
                    table.ForeignKey(
                        name: "fk_crm_snapshots_invitados_invitado_id",
                        column: x => x.invitado_id,
                        principalTable: "invitados",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_crm_snapshots_evaluated_on",
                table: "crm_snapshots",
                column: "evaluated_on");

            migrationBuilder.CreateIndex(
                name: "ix_crm_snapshots_status",
                table: "crm_snapshots",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_snapshots");
        }
    }
}
