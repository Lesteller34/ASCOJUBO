using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Academico;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>Catálogo de cursos (RF-004), con sus materias y requisitos previos.</summary>
[Permiso(Modulos.CursosGrupos, AccionPermiso.Consultar)]
public class CursosController : Controller
{
    // Servicio de cursos y servicio de permisos.
    private readonly ICursoService _cursos;
    private readonly IPermisoService _permisos;

    /// <summary>Recibe los servicios por inyección.</summary>
    public CursosController(ICursoService cursos, IPermisoService permisos)
    {
        _cursos = cursos;
        _permisos = permisos;
    }

    /// <summary>GET: catálogo de cursos con filtros por texto, tipo y estado.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? buscar, TipoCurso? tipo, string? estado)
    {
        estado ??= "activos";
        bool? activo = estado switch { "activos" => true, "inactivos" => false, _ => null };
        var administra = await _cursos.PuedeAdministrarCatalogoAsync();

        return View(new CursosIndexViewModel
        {
            Buscar = buscar,
            Tipo = tipo,
            Estado = estado,
            Cursos = await _cursos.ListarAsync(new FiltroCursos(buscar, tipo, activo)),
            PuedeCrear = administra && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Crear),
            PuedeEditar = administra && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Editar),
            PuedeDesactivar = administra && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Eliminar)
        });
    }

    /// <summary>Detalle del curso: materias (para las notas) y requisitos previos (para la matrícula).</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var curso = await _cursos.ObtenerDetalleAsync(id);
        if (curso is null)
        {
            return NotFound();
        }

        return View(new CursoDetalleViewModel
        {
            Curso = curso,
            PuedeEditar = await _cursos.PuedeAdministrarCatalogoAsync()
                          && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Editar)
        });
    }

    /// <summary>POST: agrega una materia al curso.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> AgregarMateria(int id, string? nombre)
    {
        Avisar(await _cursos.AgregarMateriaAsync(id, nombre ?? string.Empty), "Materia agregada.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: elimina una materia sin notas.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> EliminarMateria(int id, int materiaId)
    {
        Avisar(await _cursos.EliminarMateriaAsync(materiaId), "Materia eliminada.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: agrega un curso como requisito previo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> AgregarRequisito(int id, int requisitoId)
    {
        Avisar(await _cursos.AgregarRequisitoAsync(id, requisitoId), "Requisito previo agregado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: quita un requisito previo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> QuitarRequisito(int id, int requisitoId)
    {
        Avisar(await _cursos.QuitarRequisitoAsync(id, requisitoId), "Requisito previo quitado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>GET: formulario de curso nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear()
    {
        if (!await _cursos.PuedeAdministrarCatalogoAsync())
        {
            return Forbid();
        }

        return View("Formulario", new CursoFormViewModel());
    }

    /// <summary>POST: crea el curso.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(CursoFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _cursos.CrearAsync(Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = $"Curso {modelo.Codigo.Trim().ToUpperInvariant()} creado. Agregue sus materias desde «Ver».";
                return RedirectToAction(nameof(Index));
            }

            AgregarErrores(resultado);
        }

        modelo.Id = null;
        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición de un curso.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        if (!await _cursos.PuedeAdministrarCatalogoAsync())
        {
            return Forbid();
        }

        var curso = await _cursos.ObtenerAsync(id);
        if (curso is null)
        {
            return NotFound();
        }

        return View("Formulario", new CursoFormViewModel
        {
            Id = curso.Id,
            Codigo = curso.Codigo,
            Nombre = curso.Nombre,
            Tipo = curso.Tipo,
            Descripcion = curso.Descripcion,
            NotaMinima = curso.NotaMinima
        });
    }

    /// <summary>POST: guarda los cambios del curso.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id, CursoFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _cursos.EditarAsync(id, Datos(modelo));
            if (resultado.Exito)
            {
                TempData["Exito"] = "Curso guardado.";
                return RedirectToAction(nameof(Index));
            }

            AgregarErrores(resultado);
        }

        modelo.Id = id;
        return View("Formulario", modelo);
    }

    /// <summary>POST: desactiva el curso.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Eliminar)]
    public async Task<IActionResult> Desactivar(int id)
    {
        Avisar(await _cursos.CambiarEstadoAsync(id, activo: false), "Curso desactivado: ya no se ofrece, pero conserva su historial.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>POST: activa el curso.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Activar(int id)
    {
        Avisar(await _cursos.CambiarEstadoAsync(id, activo: true), "Curso activado.");
        return RedirectToAction(nameof(Index), new { estado = "todos" });
    }

    /// <summary>Convierte el formulario en los datos que recibe el servicio.</summary>
    private static DatosCurso Datos(CursoFormViewModel m) => new(m.Codigo, m.Nombre, m.Tipo, m.Descripcion, m.NotaMinima);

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
