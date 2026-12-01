using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class ChoferLunchDashboardPhotoAndFallaNotice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "end_photo_id",
                table: "ruta_dias",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lunch_end_local_id",
                table: "ruta_dias",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lunch_ended_at",
                table: "ruta_dias",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lunch_start_local_id",
                table: "ruta_dias",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lunch_started_at",
                table: "ruta_dias",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "start_photo_id",
                table: "ruta_dias",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "invitado_id",
                table: "avisos_oficina",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "unidad_id",
                table: "avisos_oficina",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_avisos_oficina_unidad_id",
                table: "avisos_oficina",
                column: "unidad_id");

            migrationBuilder.AddForeignKey(
                name: "fk_avisos_oficina_unidades_unidad_id",
                table: "avisos_oficina",
                column: "unidad_id",
                principalTable: "unidades",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_avisos_oficina_unidades_unidad_id",
                table: "avisos_oficina");

            migrationBuilder.DropIndex(
                name: "ix_avisos_oficina_unidad_id",
                table: "avisos_oficina");

            migrationBuilder.DropColumn(
                name: "end_photo_id",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "lunch_end_local_id",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "lunch_ended_at",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "lunch_start_local_id",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "lunch_started_at",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "start_photo_id",
                table: "ruta_dias");

            migrationBuilder.DropColumn(
                name: "unidad_id",
                table: "avisos_oficina");

            migrationBuilder.AlterColumn<int>(
                name: "invitado_id",
                table: "avisos_oficina",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
