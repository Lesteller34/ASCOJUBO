using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Academico;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>RF-002: registro y gestión de profesores (cursos que imparte y sedes donde trabaja).</summary>
[Permiso(Modulos.Profesores, AccionPermiso.Consultar)]
public class ProfesoresController : Controller
{
    // Servicios de profesores, estudiantes (para las sedes), cursos, grupos y permisos.
    private readonly IProfesorService _profesores;
    private readonly IEstudianteService _estudiantes;
    private readonly ICursoService _cursos;
    private readonly IGrupoService _grupos;
    private readonly IPermisoService _permisos;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public ProfesoresController(
        IProfesorService profesores, IEstudianteService estudiantes, ICursoService cursos, IGrupoService grupos,
        IPermisoService permisos)
    {
        _profesores = profesores;
        _estudiantes = estudiantes;
        _cursos = cursos;
        _grupos = grupos;
        _permisos = permisos;
    }

    /// <summary>GET: lista paginada de profesores con filtros por texto, sede, curso y estado.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? buscar, int? sedeId, int? cursoId, string? estado, int pagina = 1)
    {
        estado ??= "activos";
        bool? activo = estado switch { "activos" => true, "inactivos" => false, _ => null };

        return View(new ProfesoresIndexViewModel
        {
            Buscar = buscar,
            SedeId = sedeId,
            CursoId = cursoId,
            Estado = estado,
            Resultado = await _profesores.ListarAsync(new FiltroProfesores(buscar, sedeId, cursoId, activo, pagina)),
            Sedes = await _estudiantes.SedesConsultablesAsync(),
            Cursos = await _cursos.ActivosAsync(),
            PuedeCrear = await _permisos.TienePermisoAsync(Modulos.Profesores, AccionPermiso.Crear)
                         && (await _estudiantes.SedesModificablesAsync()).Count > 0
        });
    }

    /// <summary>GET: ficha del profesor con sus grupos asignados.</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var detalle = await _profesores.ObtenerAsync(id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(new ProfesorDetalleViewModel
        {
            Detalle = detalle,
            Grupos = await _grupos.GruposDelProfesorAsync(id),
            PuedeEditar = detalle.PuedeModificar && await _permisos.TienePermisoAsync(Modulos.Profesores, AccionPermiso.Editar),
            PuedeDesactivar = detalle.Activo && detalle.PuedeModificar
                              && await _permisos.TienePermisoAsync(Modulos.Profesores, AccionPermiso.Eliminar),
            PuedeActivar = !detalle.Activo && detalle.PuedeModificar
                           && await _permisos.TienePermisoAsync(Modulos.Profesores, AccionPermiso.Editar)
        });
    }

    /// <summary>GET: formulario de profesor nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.Profesores, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear()
    {
        var modelo = new ProfesorFormViewModel();
        await CargarOpcionesAsync(modelo);
        if (modelo.SedesDisponibles.Count == 1)
        {
            modelo.SedeIds.Add(modelo.SedesDisponibles[0].Id);
        }

        return View("Formulario", modelo);
    }

    /// <summary>POST: registra al profesor.</summary>
    [HttpPost]
    [Permiso(Modulos.Profesores, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(ProfesorFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var (resultado, id) = await _profesores.CrearAsync(Datos(modelo));
            if (resultado.Exito && id is int nuevoId)
            {
                TempData["Exito"] = "Profesor registrado.";
                return RedirectToAction(nameof(Detalle), new { id = nuevoId });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = null;
        await CargarOpcionesAsync(modelo);
        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición.</summary>
    [HttpGet]
    [Permiso(Modulos.Profesores, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var d = await _profesores.ObtenerAsync(id);
        if (d is null)
        {
            return NotFound();
        }

        if (!d.PuedeModificar)
        {
            return Forbid();
        }

        var modelo = new ProfesorFormViewModel
        {
            Id = d.Id,
            Cedula = d.Cedula,
            NombreCompleto = d.NombreCompleto,
            Correo = d.Correo,
            Telefono = d.Telefono,
            MaxGrupos = d.MaxGrupos,
            SedeIds = d.SedeIds.ToList(),
            CursoIds = d.CursoIds.ToList(),
            UsuarioId = d.UsuarioId
        };
        await CargarOpcionesAsync(modelo);
        return View("Formulario", modelo);
    }

    /// <summary>POST: guarda los cambios del profesor.</summary>
    [HttpPost]
    [Permiso(Modulos.Profesores, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id, ProfesorFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _profesores.EditarAsync(id, Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = "Datos del profesor guardados.";
                return RedirectToAction(nameof(Detalle), new { id });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = id;
        await CargarOpcionesAsync(modelo);
        return View("Formulario", modelo);
    }

    /// <summary>POST: desactiva al profesor.</summary>
    [HttpPost]
    [Permiso(Modulos.Profesores, AccionPermiso.Eliminar)]
    public async Task<IActionResult> Desactivar(int id)
    {
        Avisar(await _profesores.CambiarEstadoAsync(id, activo: false), "Profesor desactivado. Su historial se conserva.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: activa al profesor.</summary>
    [HttpPost]
    [Permiso(Modulos.Profesores, AccionPermiso.Editar)]
    public async Task<IActionResult> Activar(int id)
    {
        Avisar(await _profesores.CambiarEstadoAsync(id, activo: true), "Profesor activado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>Llena las listas de sedes, cursos y cuentas Docente del formulario.</summary>
    private async Task CargarOpcionesAsync(ProfesorFormViewModel modelo)
    {
        modelo.SedesDisponibles = await _estudiantes.SedesModificablesAsync();
        modelo.CursosDisponibles = await _cursos.ActivosAsync();
        modelo.CuentasDocentes = await _profesores.CuentasDocentesDisponiblesAsync(modelo.Id);
    }

    /// <summary>Convierte el formulario en los datos que recibe el servicio.</summary>
    private static DatosProfesor Datos(ProfesorFormViewModel m) =>
        new(m.Cedula, m.NombreCompleto, m.Correo, m.Telefono, m.MaxGrupos, m.SedeIds, m.CursoIds, m.UsuarioId);

    /// <summary>Pasa los errores del servicio al formulario para mostrarlos.</summary>
    private void AgregarErrores(Resultado resultado)
    {
        foreach (var error in resultado.Errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    /// <summary>Guarda en TempData el mensaje de éxito o de error para mostrarlo después de redirigir.</summary>
    private void Avisar(Resultado resultado, string exito)
    {
        if (resultado.Exito)
        {
            TempData["Exito"] = exito;
        }
        else
        {
            TempData["Error"] = string.Join(" ", resultado.Errores);
        }
    }
}
