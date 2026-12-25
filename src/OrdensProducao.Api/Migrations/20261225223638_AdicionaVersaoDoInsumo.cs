using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdensProducao.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaVersaoDoInsumo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Versao",
                table: "Insumos",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Insumos");
        }
    }
}
