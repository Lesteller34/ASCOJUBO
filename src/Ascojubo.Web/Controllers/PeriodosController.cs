using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Academico;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>Períodos lectivos (los grupos se abren por período, RF-004).</summary>
[Permiso(Modulos.CursosGrupos, AccionPermiso.Consultar)]
public class PeriodosController : Controller
{
    // Servicios de períodos, alcance por sede y permisos.
    private readonly IPeriodoService _periodos;
    private readonly IAccesoSedeService _acceso;
    private readonly IPermisoService _permisos;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public PeriodosController(IPeriodoService periodos, IAccesoSedeService acceso, IPermisoService permisos)
    {
        _periodos = periodos;
        _acceso = acceso;
        _permisos = permisos;
    }

    /// <summary>GET: lista de períodos.</summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Los botones se muestran solo a quien puede usarlos; el servicio vuelve a validar al guardar.
        var global = (await _acceso.ObtenerAsync()).EscrituraGlobal;
        return View(new PeriodosIndexViewModel
        {
            Periodos = await _periodos.ListarAsync(),
            PuedeCrear = global && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Crear),
            PuedeEditar = global && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Editar),
            PuedeDesactivar = global && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Eliminar)
        });
    }

    /// <summary>GET: formulario de período nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public IActionResult Crear() => View("Formulario", new PeriodoFormViewModel());

    /// <summary>POST: crea el período.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(PeriodoFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _periodos.CrearAsync(Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = $"Período {modelo.Nombre.Trim()} creado.";
                return RedirectToAction(nameof(Index));
            }

            AgregarErrores(resultado);
        }

        modelo.Id = null;
        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición de un período.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var periodo = await _periodos.ObtenerAsync(id);
        if (periodo is null)
        {
            return NotFound();
        }

        return View("Formulario", new PeriodoFormViewModel
        {
            Id = periodo.Id,
            Nombre = periodo.Nombre,
            FechaInicio = periodo.FechaInicio.ToDateTime(TimeOnly.MinValue),
            FechaFin = periodo.FechaFin.ToDateTime(TimeOnly.MinValue)
        });
    }

    /// <summary>POST: guarda los cambios del período.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id, PeriodoFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _periodos.EditarAsync(id, Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = "Período guardado.";
                return RedirectToAction(nameof(Index));
            }

            AgregarErrores(resultado);
        }

        modelo.Id = id;
        return View("Formulario", modelo);
    }

    /// <summary>POST: desactiva el período.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Eliminar)]
    public async Task<IActionResult> Desactivar(int id)
    {
        Avisar(await _periodos.CambiarEstadoAsync(id, activo: false), "Período desactivado: ya no aparece para abrir grupos nuevos.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>POST: activa el período.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Activar(int id)
    {
        Avisar(await _periodos.CambiarEstadoAsync(id, activo: true), "Período activado.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Convierte el formulario en los datos que recibe el servicio (fechas sin hora).</summary>
    private static DatosPeriodo Datos(PeriodoFormViewModel m) =>
        new(m.Nombre, DateOnly.FromDateTime(m.FechaInicio!.Value), DateOnly.FromDateTime(m.FechaFin!.Value));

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
