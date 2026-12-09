using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ascojubo.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModuloAdministrador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SedeUnica",
                table: "AspNetRoles",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SedeUnica",
                table: "AspNetRoles");
        }
    }
}
