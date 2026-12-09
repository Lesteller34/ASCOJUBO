using System.Globalization;
using System.Text;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.Services.Reportes;
using Ascojubo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.Controllers;

/// <summary>RF-008: reportes consolidados entre sedes, con filtros y exportación a CSV (se abre en Excel).</summary>
[Permiso(Modulos.Reportes, AccionPermiso.Consultar)]
public class ReportesController : Controller
{
    // Servicios de reportes y de las listas de filtros (sedes, cursos, períodos).
    private readonly IReporteService _reportes;
    private readonly IEstudianteService _estudiantes;
    private readonly ICursoService _cursos;
    private readonly IPeriodoService _periodos;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public ReportesController(IReporteService reportes, IEstudianteService estudiantes, ICursoService cursos, IPeriodoService periodos)
    {
        _reportes = reportes;
        _estudiantes = estudiantes;
        _cursos = cursos;
        _periodos = periodos;
    }

    /// <summary>GET: reportes consolidados con filtros por sede, curso y período.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(int? sedeId, int? cursoId, int? periodoId)
    {
        var modelo = new ReportesViewModel
        {
            SedeId = sedeId,
            CursoId = cursoId,
            PeriodoId = periodoId,
            Reporte = await _reportes.GenerarAsync(new FiltroReportes(sedeId, cursoId, periodoId)),
            Sedes = await _estudiantes.SedesConsultablesAsync(),
            Cursos = await _cursos.ActivosAsync(),
            Periodos = (await _periodos.ListarAsync()).Select(p => new SelectListItem(p.Nombre, p.Id.ToString())).ToList()
        };

        // Descripción de los filtros para el encabezado impreso.
        var partes = new List<string>
        {
            "Sede: " + (modelo.Sedes.FirstOrDefault(s => s.Id == sedeId)?.Nombre ?? "todas"),
            "Curso: " + (modelo.Cursos.FirstOrDefault(c => c.Id == cursoId)?.Nombre ?? "todos"),
            "Período: " + (modelo.Periodos.FirstOrDefault(p => p.Value == periodoId?.ToString())?.Text ?? "todos")
        };
        modelo.DescripcionFiltros = string.Join(" · ", partes);

        return View(modelo);
    }

    /// <summary>
    /// Descarga un reporte en CSV separado por punto y coma (formato que Excel en español abre directamente).
    /// tipo = "matricula", "grupos" o "certificados".
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Exportar(string tipo, int? sedeId, int? cursoId, int? periodoId)
    {
        var reporte = await _reportes.GenerarAsync(new FiltroReportes(sedeId, cursoId, periodoId));
        var csv = new StringBuilder();

        switch (tipo)
        {
            case "matricula":
                Linea(csv, "Sede", "Grupos", "Cupo total", "Matrículas activas", "Retiradas", "Aprobadas", "Ocupación %");
                foreach (var f in reporte.MatriculaPorSede)
                {
                    Linea(csv, f.Sede, f.Grupos, f.CupoTotal, f.Activas, f.Retiradas, f.Aprobadas, f.Ocupacion);
                }
                break;

            case "grupos":
                Linea(csv, "Sede", "Grupo", "Curso", "Período", "Profesor", "Matriculados", "Cupo", "Estado");
                foreach (var g in reporte.Grupos)
                {
                    Linea(csv, g.Sede, g.Codigo, g.Curso, g.Periodo, g.Profesor ?? "Sin asignar", g.Matriculados, g.Cupo,
                        g.Abierto ? "Abierto" : "Cerrado");
                }
                break;

            case "certificados":
                Linea(csv, "Sede", "Curso", "Certificados emitidos");
                foreach (var c in reporte.Certificados)
                {
                    Linea(csv, c.Sede, c.Curso, c.Cantidad);
                }
                break;

            default:
                return BadRequest();
        }

        // UTF-8 con BOM para que Excel muestre bien las tildes.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(bytes, "text/csv", $"Reporte {tipo} {DateTime.Now:yyyy-MM-dd}.csv");
    }

    /// <summary>Escribe una línea CSV; cada valor va entre comillas y las comillas internas se duplican.</summary>
    private static void Linea(StringBuilder csv, params object[] valores)
    {
        csv.AppendLine(string.Join(";", valores.Select(v =>
            "\"" + Convert.ToString(v, CultureInfo.InvariantCulture)!.Replace("\"", "\"\"") + "\"")));
    }
}
