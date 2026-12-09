using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ascojubo.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class CertificacionesReportes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Certificados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Consecutivo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CodigoVerificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MatriculaId = table.Column<int>(type: "int", nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmitidoPorId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    NombreEstudiante = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Cedula = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CursoId = table.Column<int>(type: "int", nullable: false),
                    CodigoCurso = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NombreCurso = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SedeId = table.Column<int>(type: "int", nullable: false),
                    Sede = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PeriodoId = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NotaFinal = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Archivo = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Certificados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Certificados_AspNetUsers_EmitidoPorId",
                        column: x => x.EmitidoPorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Certificados_Matriculas_MatriculaId",
                        column: x => x.MatriculaId,
                        principalTable: "Matriculas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesCertificacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MatriculaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ExpedienteCompleto = table.Column<bool>(type: "bit", nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CertificadoId = table.Column<int>(type: "int", nullable: true),
                    SedeId = table.Column<int>(type: "int", nullable: false),
                    CursoId = table.Column<int>(type: "int", nullable: false),
                    PeriodoId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesCertificacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesCertificacion_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesCertificacion_Matriculas_MatriculaId",
                        column: x => x.MatriculaId,
                        principalTable: "Matriculas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Certificados_Consecutivo",
                table: "Certificados",
                column: "Consecutivo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Certificados_EmitidoPorId",
                table: "Certificados",
                column: "EmitidoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Certificados_FechaEmision",
                table: "Certificados",
                column: "FechaEmision");

            migrationBuilder.CreateIndex(
                name: "IX_Certificados_MatriculaId",
                table: "Certificados",
                column: "MatriculaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Certificados_SedeId_CursoId_PeriodoId",
                table: "Certificados",
                columns: new[] { "SedeId", "CursoId", "PeriodoId" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCertificacion_Fecha",
                table: "SolicitudesCertificacion",
                column: "Fecha");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCertificacion_MatriculaId",
                table: "SolicitudesCertificacion",
                column: "MatriculaId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCertificacion_SedeId_CursoId_PeriodoId",
                table: "SolicitudesCertificacion",
                columns: new[] { "SedeId", "CursoId", "PeriodoId" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesCertificacion_UsuarioId",
                table: "SolicitudesCertificacion",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Certificados");

            migrationBuilder.DropTable(
                name: "SolicitudesCertificacion");
        }
    }
}
