using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddFormasPagoCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hand-edited (see CLAUDE.md › Migraciones): the old PaymentMethod text columns are
            // converted to the new catalog rows (Efectivo → 1, Transferencia → 5, Tarjeta → 6)
            // before they are dropped, so no payment, corte line or promotion loses its forma de pago.
            migrationBuilder.CreateTable(
                name: "formas_pago",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    active = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    modified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    modified_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_formas_pago", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "formas_pago",
                columns: new[] { "id", "active", "created_at", "created_by", "modified_at", "modified_by", "name", "sort_order" },
                values: new object[,]
                {
                    { 1, true, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "Efectivo", 10 },
                    { 2, true, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "Tarjeta de crédito", 20 },
                    { 3, true, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "Tarjeta de débito", 30 },
                    { 4, true, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "CoDi", 40 },
                    { 5, true, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "Transferencia", 50 },
                    { 6, false, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, null, "Tarjeta", 60 }
                });

            migrationBuilder.AddColumn<int>(
                name: "forma_pago_id",
                table: "reference_payments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "forma_pago_id",
                table: "corte_caja_lines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "forma_pago_id",
                table: "promociones",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("UPDATE reference_payments SET forma_pago_id = CASE method WHEN 'Efectivo' THEN 1 WHEN 'Transferencia' THEN 5 WHEN 'Tarjeta' THEN 6 END;");

            migrationBuilder.Sql("UPDATE corte_caja_lines SET forma_pago_id = CASE method WHEN 'Efectivo' THEN 1 WHEN 'Transferencia' THEN 5 WHEN 'Tarjeta' THEN 6 END;");

            migrationBuilder.Sql("UPDATE promociones SET forma_pago_id = CASE payment_method WHEN 'Efectivo' THEN 1 WHEN 'Transferencia' THEN 5 WHEN 'Tarjeta' THEN 6 END WHERE payment_method IS NOT NULL;");

            migrationBuilder.AlterColumn<int>(
                name: "forma_pago_id",
                table: "reference_payments",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "forma_pago_id",
                table: "corte_caja_lines",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "ix_corte_caja_lines_corte_caja_id_method",
                table: "corte_caja_lines");

            migrationBuilder.DropColumn(
                name: "method",
                table: "reference_payments");

            migrationBuilder.DropColumn(
                name: "payment_method",
                table: "promociones");

            migrationBuilder.DropColumn(
                name: "method",
                table: "corte_caja_lines");

            migrationBuilder.CreateIndex(
                name: "ix_reference_payments_forma_pago_id",
                table: "reference_payments",
                column: "forma_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_promociones_forma_pago_id",
                table: "promociones",
                column: "forma_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_corte_caja_lines_corte_caja_id_forma_pago_id",
                table: "corte_caja_lines",
                columns: new[] { "corte_caja_id", "forma_pago_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_corte_caja_lines_forma_pago_id",
                table: "corte_caja_lines",
                column: "forma_pago_id");

            migrationBuilder.CreateIndex(
                name: "ix_formas_pago_name",
                table: "formas_pago",
                column: "name",
                unique: true,
                filter: "[active] = 1");

            migrationBuilder.AddForeignKey(
                name: "fk_corte_caja_lines_formas_pago_forma_pago_id",
                table: "corte_caja_lines",
                column: "forma_pago_id",
                principalTable: "formas_pago",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_promociones_formas_pago_forma_pago_id",
                table: "promociones",
                column: "forma_pago_id",
                principalTable: "formas_pago",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_reference_payments_formas_pago_forma_pago_id",
                table: "reference_payments",
                column: "forma_pago_id",
                principalTable: "formas_pago",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Lossy on purpose: the old enum only knew Efectivo, Tarjeta and Transferencia, so credit,
            // debit and any added forma go back as Tarjeta and CoDi as Transferencia. A corte with two
            // lines that end up with the same text makes the old unique index fail; fix those by hand.
            migrationBuilder.AddColumn<string>(
                name: "method",
                table: "reference_payments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "method",
                table: "corte_caja_lines",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payment_method",
                table: "promociones",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("UPDATE reference_payments SET method = CASE forma_pago_id WHEN 1 THEN 'Efectivo' WHEN 4 THEN 'Transferencia' WHEN 5 THEN 'Transferencia' ELSE 'Tarjeta' END;");

            migrationBuilder.Sql("UPDATE corte_caja_lines SET method = CASE forma_pago_id WHEN 1 THEN 'Efectivo' WHEN 4 THEN 'Transferencia' WHEN 5 THEN 'Transferencia' ELSE 'Tarjeta' END;");

            migrationBuilder.Sql("UPDATE promociones SET payment_method = CASE forma_pago_id WHEN 1 THEN 'Efectivo' WHEN 4 THEN 'Transferencia' WHEN 5 THEN 'Transferencia' ELSE 'Tarjeta' END WHERE forma_pago_id IS NOT NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "method",
                table: "reference_payments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "method",
                table: "corte_caja_lines",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.DropForeignKey(
                name: "fk_corte_caja_lines_formas_pago_forma_pago_id",
                table: "corte_caja_lines");

            migrationBuilder.DropForeignKey(
                name: "fk_promociones_formas_pago_forma_pago_id",
                table: "promociones");

            migrationBuilder.DropForeignKey(
                name: "fk_reference_payments_formas_pago_forma_pago_id",
                table: "reference_payments");

            migrationBuilder.DropIndex(
                name: "ix_reference_payments_forma_pago_id",
                table: "reference_payments");

            migrationBuilder.DropIndex(
                name: "ix_promociones_forma_pago_id",
                table: "promociones");

            migrationBuilder.DropIndex(
                name: "ix_corte_caja_lines_corte_caja_id_forma_pago_id",
                table: "corte_caja_lines");

            migrationBuilder.DropIndex(
                name: "ix_corte_caja_lines_forma_pago_id",
                table: "corte_caja_lines");

            migrationBuilder.DropColumn(
                name: "forma_pago_id",
                table: "reference_payments");

            migrationBuilder.DropColumn(
                name: "forma_pago_id",
                table: "promociones");

            migrationBuilder.DropColumn(
                name: "forma_pago_id",
                table: "corte_caja_lines");

            migrationBuilder.DropTable(
                name: "formas_pago");

            migrationBuilder.CreateIndex(
                name: "ix_corte_caja_lines_corte_caja_id_method",
                table: "corte_caja_lines",
                columns: new[] { "corte_caja_id", "method" },
                unique: true);
        }
    }
}
