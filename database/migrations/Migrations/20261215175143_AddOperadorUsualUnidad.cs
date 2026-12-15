using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanCom.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class AddOperadorUsualUnidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "usual_unidad_id",
                table: "operadores",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_operadores_usual_unidad_id",
                table: "operadores",
                column: "usual_unidad_id");

            migrationBuilder.AddForeignKey(
                name: "fk_operadores_unidades_usual_unidad_id",
                table: "operadores",
                column: "usual_unidad_id",
                principalTable: "unidades",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_operadores_unidades_usual_unidad_id",
                table: "operadores");

            migrationBuilder.DropIndex(
                name: "ix_operadores_usual_unidad_id",
                table: "operadores");

            migrationBuilder.DropColumn(
                name: "usual_unidad_id",
                table: "operadores");
        }
    }
}
