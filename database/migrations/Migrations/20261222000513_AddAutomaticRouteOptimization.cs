using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddAutomaticRouteOptimization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "auto_optimized_at",
                table: "ruta_dias",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "late_checked_parada_id",
                table: "ruta_dias",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "order_stamp",
                table: "ruta_dias",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suggested_at",
                table: "ruta_dias",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "suggested_order",
                table: "ruta_dias",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "suggestion_text",
                table: "ruta_dias",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ruta_dia_id",
                table: "avisos_oficina",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_avisos_oficina_ruta_dia_id",
                table: "avisos_oficina",
                column: "ruta_dia_id");

            migrationBuilder.AddForeignKey(
                name: "fk_avisos_oficina_ruta_dias_ruta_dia_id",
                table: "avisos_oficina",
                column: "ruta_dia_id",
                principalTable: "ruta_dias",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_avisos_oficina_ruta_dias_ruta_dia_id",
                table: "avisos_oficina");

            migrationBuilder.DropIndex(
                name: "ix_avisos_oficina_ruta_dia_id",
                table: "avisos_oficina");

            migrationBuilder.DropColumn(
                name: "auto_optimized_at",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "late_checked_parada_id",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "order_stamp",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "suggested_at",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "suggested_order",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "suggestion_text",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "ruta_dia_id",
                table: "avisos_oficina");
        }
    }
}
