using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.Services.Certificaciones;
using Ascojubo.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>
/// RF-007: generación y consulta de certificaciones. Emitir exige el permiso «Crear» del módulo
/// Certificaciones; el servicio revisa además el expediente y la sede.
/// </summary>
[Permiso(Modulos.Certificaciones, AccionPermiso.Consultar)]
public class CertificacionesController : Controller
{
    // Servicios de certificados, estudiantes, cursos y permisos; administrador de usuarios.
    private readonly ICertificadoService _certificados;
    private readonly IEstudianteService _estudiantes;
    private readonly ICursoService _cursos;
    private readonly IPermisoService _permisos;
    private readonly UserManager<Usuario> _usuarios;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public CertificacionesController(
        ICertificadoService certificados, IEstudianteService estudiantes, ICursoService cursos,
        IPermisoService permisos, UserManager<Usuario> usuarios)
    {
        _certificados = certificados;
        _estudiantes = estudiantes;
        _cursos = cursos;
        _permisos = permisos;
        _usuarios = usuarios;
    }

    /// <summary>Historial de certificados emitidos, con filtros.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? buscar, int? sedeId, int? cursoId, DateTime? desde, DateTime? hasta, int pagina = 1)
    {
        return View(new HistorialCertificadosViewModel
        {
            Buscar = buscar,
            SedeId = sedeId,
            CursoId = cursoId,
            Desde = desde,
            Hasta = hasta,
            Resultado = await _certificados.HistorialAsync(new FiltroCertificados(buscar, sedeId, cursoId, desde, hasta, pagina)),
            Sedes = await _estudiantes.SedesConsultablesAsync(),
            Cursos = await _cursos.ActivosAsync()
        });
    }

    /// <summary>Buscar al estudiante por cédula y ver el expediente de cada matrícula.</summary>
    [HttpGet]
    public async Task<IActionResult> Solicitar(string? cedula, int? emitido)
    {
        var modelo = new SolicitarCertificadoViewModel
        {
            Cedula = cedula,
            PuedeEmitir = await _permisos.TienePermisoAsync(Modulos.Certificaciones, AccionPermiso.Crear),
            CertificadoEmitidoId = emitido
        };

        if (!string.IsNullOrWhiteSpace(cedula))
        {
            modelo.Estudiante = await _certificados.BuscarEstudianteAsync(cedula);
            if (modelo.Estudiante is not null)
            {
                modelo.Expedientes = await _certificados.ExpedientesAsync(modelo.Estudiante.Id);
            }
        }

        return View(modelo);
    }

    /// <summary>Solicitar el certificado de una matrícula: se emite solo si no hay materias pendientes.</summary>
    [HttpPost]
    [Permiso(Modulos.Certificaciones, AccionPermiso.Crear)]
    public async Task<IActionResult> Solicitar(int matriculaId, string? cedula)
    {
        var (resultado, certificadoId) = await _certificados.SolicitarAsync(matriculaId, _usuarios.GetUserId(User)!);

        if (resultado.Exito)
        {
            TempData["Exito"] = "Certificado emitido y registrado. Puede descargarlo ahora o desde el historial.";
            return RedirectToAction(nameof(Solicitar), new { cedula, emitido = certificadoId });
        }

        // Rechazo: se muestra el motivo (por ejemplo, las materias pendientes).
        TempData["Error"] = string.Join(" ", resultado.Errores);
        return RedirectToAction(nameof(Solicitar), new { cedula });
    }

    /// <summary>Descargar el PDF guardado (idéntico al emitido).</summary>
    [HttpGet]
    public async Task<IActionResult> Descargar(int id)
    {
        var archivo = await _certificados.DescargarAsync(id);
        return archivo is null
            ? NotFound()
            : File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
    }
}
