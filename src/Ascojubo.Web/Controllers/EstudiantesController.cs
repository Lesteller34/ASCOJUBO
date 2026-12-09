using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Academico;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>RF-001: registro, consulta, edición y baja de estudiantes, con filtro por sede en el servidor.</summary>
[Permiso(Modulos.Estudiantes, AccionPermiso.Consultar)]
public class EstudiantesController : Controller
{
    // Servicios de estudiantes, matrículas y permisos; administrador de usuarios.
    private readonly IEstudianteService _estudiantes;
    private readonly IMatriculaService _matriculas;
    private readonly IPermisoService _permisos;
    private readonly UserManager<Usuario> _usuarios;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public EstudiantesController(
        IEstudianteService estudiantes, IMatriculaService matriculas, IPermisoService permisos, UserManager<Usuario> usuarios)
    {
        _estudiantes = estudiantes;
        _matriculas = matriculas;
        _permisos = permisos;
        _usuarios = usuarios;
    }

    /// <summary>GET: lista paginada de estudiantes con filtros por texto, sede y estado.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? buscar, int? sedeId, string? estado, int pagina = 1)
    {
        estado ??= "activos";
        bool? activo = estado switch { "activos" => true, "inactivos" => false, _ => null };

        var modelo = new EstudiantesIndexViewModel
        {
            Buscar = buscar,
            SedeId = sedeId,
            Estado = estado,
            Resultado = await _estudiantes.ListarAsync(new FiltroEstudiantes(buscar, sedeId, activo, pagina)),
            Sedes = await _estudiantes.SedesConsultablesAsync(),
            PuedeCrear = await _permisos.TienePermisoAsync(Modulos.Estudiantes, AccionPermiso.Crear)
                         && (await _estudiantes.SedesModificablesAsync()).Count > 0
        };

        return View(modelo);
    }

    /// <summary>GET: ficha del estudiante con sus matrículas y los grupos donde se puede matricular.</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var detalle = await _estudiantes.ObtenerAsync(id);
        if (detalle is null)
        {
            // También cuando existe pero es de una sede que el usuario no puede consultar.
            return NotFound();
        }

        // Matricular desde la ficha: requiere el permiso de crear en «Cursos y grupos».
        var puedeMatricular = detalle.Activo && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Crear);

        return View(new EstudianteDetalleViewModel
        {
            Detalle = detalle,
            Matriculas = await _matriculas.DelEstudianteAsync(id),
            PuedeMatricular = puedeMatricular,
            GruposDisponibles = puedeMatricular ? await _matriculas.GruposDisponiblesParaAsync(id) : new(),
            PuedeEditar = detalle.Activo && detalle.PuedeModificar
                          && await _permisos.TienePermisoAsync(Modulos.Estudiantes, AccionPermiso.Editar),
            PuedeDarDeBaja = detalle.Activo && detalle.PuedeModificar
                             && await _permisos.TienePermisoAsync(Modulos.Estudiantes, AccionPermiso.Eliminar),
            PuedeReactivar = !detalle.Activo && detalle.PuedeModificar
                             && await _permisos.TienePermisoAsync(Modulos.Estudiantes, AccionPermiso.Editar)
        });
    }

    /// <summary>GET: formulario de estudiante nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear()
    {
        var modelo = new EstudianteFormViewModel { SedesDisponibles = await _estudiantes.SedesModificablesAsync() };
        if (modelo.SedesDisponibles.Count == 1)
        {
            modelo.SedeId = modelo.SedesDisponibles[0].Id;
        }

        return View("Formulario", modelo);
    }

    /// <summary>POST: registra al estudiante.</summary>
    [HttpPost]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(EstudianteFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var (resultado, id) = await _estudiantes.CrearAsync(Datos(modelo), _usuarios.GetUserId(User)!);
            if (resultado.Exito && id is int nuevoId)
            {
                TempData["Exito"] = "Estudiante registrado. Ya es visible para las otras sedes.";
                return RedirectToAction(nameof(Detalle), new { id = nuevoId });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = null;
        modelo.SedesDisponibles = await _estudiantes.SedesModificablesAsync();
        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición.</summary>
    [HttpGet]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var detalle = await _estudiantes.ObtenerAsync(id);
        if (detalle is null)
        {
            return NotFound();
        }

        if (!detalle.PuedeModificar)
        {
            return Forbid();
        }

        if (!detalle.Activo)
        {
            TempData["Error"] = "El estudiante está dado de baja. Reactívelo antes de editarlo.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        return View("Formulario", new EstudianteFormViewModel
        {
            Id = detalle.Id,
            Cedula = detalle.Cedula,
            NombreCompleto = detalle.NombreCompleto,
            Correo = detalle.Correo,
            Telefono = detalle.Telefono,
            SedeId = detalle.SedeId,
            ConsentimientoDatos = detalle.ConsentimientoDatos,
            SedesDisponibles = await _estudiantes.SedesModificablesAsync()
        });
    }

    /// <summary>POST: guarda los cambios del estudiante.</summary>
    [HttpPost]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id, EstudianteFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _estudiantes.EditarAsync(id, Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = "Datos del estudiante guardados.";
                return RedirectToAction(nameof(Detalle), new { id });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = id;
        modelo.SedesDisponibles = await _estudiantes.SedesModificablesAsync();
        return View("Formulario", modelo);
    }

    /// <summary>POST: da de baja al estudiante con un motivo.</summary>
    [HttpPost]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Eliminar)]
    public async Task<IActionResult> DarDeBaja(int id, string? motivo)
    {
        var resultado = await _estudiantes.DarDeBajaAsync(id, motivo ?? string.Empty, _usuarios.GetUserId(User)!);
        Avisar(resultado, "Estudiante dado de baja. Su historial se conserva.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: reactiva al estudiante.</summary>
    [HttpPost]
    [Permiso(Modulos.Estudiantes, AccionPermiso.Editar)]
    public async Task<IActionResult> Reactivar(int id)
    {
        var resultado = await _estudiantes.ReactivarAsync(id);
        Avisar(resultado, "Estudiante reactivado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>RF-006 desde la ficha del estudiante: elegir un grupo abierto con cupo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Matricular(int id, int? grupoId)
    {
        var resultado = grupoId is int g
            ? await _matriculas.MatricularAsync(g, id, _usuarios.GetUserId(User)!)
            : Resultado.Error("Seleccione un grupo.");
        Avisar(resultado, "Estudiante matriculado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>Convierte el formulario en los datos que recibe el servicio.</summary>
    private static DatosEstudiante Datos(EstudianteFormViewModel m) =>
        new(m.Cedula, m.NombreCompleto, m.Correo, m.Telefono, m.SedeId ?? 0, m.ConsentimientoDatos);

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
