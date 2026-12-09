using System.Globalization;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Academico;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.Controllers;

/// <summary>
/// Grupos (RF-004), asignación de profesores (RF-005), matrícula (RF-006) y planilla de notas.
/// Todas las acciones exigen el permiso del módulo «Cursos y grupos»; además, los servicios
/// validan que la sede del grupo esté dentro del alcance del usuario.
/// </summary>
[Permiso(Modulos.CursosGrupos, AccionPermiso.Consultar)]
public class GruposController : Controller
{
    // Servicios que usa el módulo «Cursos y grupos» y administrador de usuarios.
    private readonly IGrupoService _grupos;
    private readonly IMatriculaService _matriculas;
    private readonly ICursoService _cursos;
    private readonly IPeriodoService _periodos;
    private readonly IEstudianteService _estudiantes;
    private readonly IPermisoService _permisos;
    private readonly IAccesoSedeService _acceso;
    private readonly UserManager<Usuario> _usuarios;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public GruposController(
        IGrupoService grupos, IMatriculaService matriculas, ICursoService cursos, IPeriodoService periodos,
        IEstudianteService estudiantes, IPermisoService permisos, IAccesoSedeService acceso, UserManager<Usuario> usuarios)
    {
        _grupos = grupos;
        _matriculas = matriculas;
        _cursos = cursos;
        _periodos = periodos;
        _estudiantes = estudiantes;
        _permisos = permisos;
        _acceso = acceso;
        _usuarios = usuarios;
    }

    /// <summary>Id del usuario que hace la acción (se guarda en matrículas y notas).</summary>
    private string UsuarioId => _usuarios.GetUserId(User)!;

    // ---------- Lista ----------

    /// <summary>GET: lista paginada de grupos con filtros (el Docente ve solo los suyos).</summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? buscar, int? periodoId, int? sedeId, int? cursoId, string? estado, int pagina = 1)
    {
        estado ??= "abiertos";
        bool? abierto = estado switch { "abiertos" => true, "cerrados" => false, _ => null };
        var alcance = await _acceso.ObtenerAsync();

        var modelo = new GruposIndexViewModel
        {
            Buscar = buscar,
            PeriodoId = periodoId,
            SedeId = sedeId,
            CursoId = cursoId,
            Estado = estado,
            Resultado = await _grupos.ListarAsync(new FiltroGrupos(buscar, periodoId, sedeId, cursoId, abierto, pagina)),
            Periodos = (await _periodos.ListarAsync()).Select(p => new SelectListItem(p.Nombre, p.Id.ToString())).ToList(),
            Sedes = await _estudiantes.SedesConsultablesAsync(),
            Cursos = await _cursos.ActivosAsync(),
            PuedeCrear = await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Crear)
                         && (await _estudiantes.SedesModificablesAsync()).Count > 0,
            EsDocente = alcance.Lectura == AlcanceSede.GruposPropios
        };

        // El Docente ve solo sus grupos: no necesita el filtro de sede.
        if (modelo.EsDocente)
        {
            modelo.Sedes.Clear();
        }

        return View(modelo);
    }

    // ---------- Detalle: profesor, matrícula y estudiantes ----------

    /// <summary>GET: detalle del grupo: datos, profesor, matriculados y acciones según permisos.</summary>
    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var grupo = await _grupos.ObtenerAsync(id);
        if (grupo is null)
        {
            return NotFound();
        }

        var puedeEditar = grupo.PuedeModificar && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Editar);
        var modelo = new GrupoDetalleViewModel
        {
            Grupo = grupo,
            Matriculados = await _matriculas.MatriculadosAsync(id),
            PuedeEditar = puedeEditar,
            PuedeAsignarProfesor = puedeEditar,
            PuedeMatricular = grupo.PuedeModificar && grupo.Abierto
                              && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Crear),
            PuedeRetirar = puedeEditar
        };

        if (modelo.PuedeAsignarProfesor)
        {
            modelo.ProfesoresElegibles = await _grupos.ProfesoresElegiblesAsync(id);
        }

        // Si la acción anterior pidió confirmar un profesor por encima de su máximo, se muestra el aviso.
        if (TempData["ConfirmarProfesorId"] is int confirmarId)
        {
            modelo.ConfirmarProfesorId = confirmarId;
            modelo.AvisoProfesor = TempData["AvisoProfesor"] as string;
        }

        return View(modelo);
    }

    // ---------- Crear y editar ----------

    /// <summary>GET: formulario de grupo nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear()
    {
        var modelo = new GrupoFormViewModel();
        await CargarOpcionesAsync(modelo);
        if (modelo.Sedes.Count == 1)
        {
            modelo.SedeId = modelo.Sedes[0].Id;
        }

        modelo.CompletarFilasHorario();
        return View("Formulario", modelo);
    }

    /// <summary>POST: crea el grupo con sus horarios.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(GrupoFormViewModel modelo)
    {
        var horarios = LeerHorarios(modelo.Horarios);
        if (ModelState.IsValid)
        {
            var (resultado, id) = await _grupos.CrearAsync(Datos(modelo, horarios));
            if (resultado.Exito && id is int nuevoId)
            {
                TempData["Exito"] = "Grupo creado. Ahora puede asignarle un profesor y matricular estudiantes.";
                return RedirectToAction(nameof(Detalle), new { id = nuevoId });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = null;
        await CargarOpcionesAsync(modelo);
        modelo.CompletarFilasHorario();
        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición del grupo.</summary>
    [HttpGet]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id)
    {
        var grupo = await _grupos.ObtenerAsync(id);
        if (grupo is null)
        {
            return NotFound();
        }

        if (!grupo.PuedeModificar)
        {
            return Forbid();
        }

        var modelo = new GrupoFormViewModel
        {
            Id = grupo.Id,
            Codigo = grupo.Codigo,
            CursoId = grupo.CursoId,
            SedeId = grupo.SedeId,
            PeriodoId = grupo.PeriodoId,
            CupoMaximo = grupo.CupoMaximo,
            Horarios = grupo.Horarios
                .Select(h => new HorarioFilaViewModel { Dia = h.Dia, Inicio = h.Inicio.ToString("HH:mm"), Fin = h.Fin.ToString("HH:mm") })
                .ToList()
        };
        await CargarOpcionesAsync(modelo);
        modelo.CompletarFilasHorario();
        return View("Formulario", modelo);
    }

    /// <summary>POST: guarda los cambios del grupo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(int id, GrupoFormViewModel modelo)
    {
        var horarios = LeerHorarios(modelo.Horarios);
        if (ModelState.IsValid)
        {
            var resultado = await _grupos.EditarAsync(id, Datos(modelo, horarios));
            if (resultado.Exito)
            {
                TempData["Exito"] = "Grupo guardado.";
                return RedirectToAction(nameof(Detalle), new { id });
            }

            AgregarErrores(resultado);
        }

        modelo.Id = id;
        await CargarOpcionesAsync(modelo);
        modelo.CompletarFilasHorario();
        return View("Formulario", modelo);
    }

    /// <summary>POST: cierra el grupo (no recibe más matrículas).</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Cerrar(int id)
    {
        Avisar(await _grupos.CambiarEstadoAsync(id, abierto: false), "Grupo cerrado: ya no recibe matrículas nuevas.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: vuelve a abrir el grupo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Abrir(int id)
    {
        Avisar(await _grupos.CambiarEstadoAsync(id, abierto: true), "Grupo abierto nuevamente.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    // ---------- RF-005: profesor ----------

    /// <summary>POST: asigna un profesor; si supera su máximo, vuelve al detalle pidiendo confirmación.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> AsignarProfesor(int id, int profesorId, bool confirmar = false)
    {
        var asignacion = await _grupos.AsignarProfesorAsync(id, profesorId, confirmar);

        if (asignacion.RequiereConfirmacion)
        {
            // Se vuelve al detalle mostrando el aviso y un botón para confirmar.
            TempData["ConfirmarProfesorId"] = profesorId;
            TempData["AvisoProfesor"] = asignacion.Aviso;
        }
        else if (asignacion.Resultado.Exito)
        {
            TempData["Exito"] = asignacion.Aviso ?? "Profesor asignado al grupo.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", asignacion.Resultado.Errores);
        }

        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: quita el profesor del grupo.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> QuitarProfesor(int id)
    {
        Avisar(await _grupos.QuitarProfesorAsync(id), "Profesor quitado del grupo.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    // ---------- RF-006: matrícula ----------

    /// <summary>POST: matricula a un estudiante por su cédula.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Crear)]
    public async Task<IActionResult> Matricular(int id, string? cedula)
    {
        Avisar(await _matriculas.MatricularPorCedulaAsync(id, cedula ?? string.Empty, UsuarioId), "Estudiante matriculado.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    /// <summary>POST: retira una matrícula.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Retirar(int id, int matriculaId)
    {
        Avisar(await _matriculas.RetirarAsync(matriculaId, UsuarioId), "Matrícula retirada: el cupo quedó libre.");
        return RedirectToAction(nameof(Detalle), new { id });
    }

    // ---------- Notas ----------

    /// <summary>GET: planilla de notas del grupo (editable o solo de consulta según el usuario).</summary>
    [HttpGet]
    public async Task<IActionResult> Notas(int id)
    {
        var planilla = await _matriculas.PlanillaAsync(id);
        if (planilla is null)
        {
            return NotFound();
        }

        return View(new NotasViewModel
        {
            Planilla = planilla,
            // Editar exige el permiso y la sede del grupo (el Docente solo consulta).
            PuedeEditar = planilla.PuedeEditar && await _permisos.TienePermisoAsync(Modulos.CursosGrupos, AccionPermiso.Editar)
        });
    }

    /// <summary>POST: guarda las notas de la planilla.</summary>
    [HttpPost]
    [Permiso(Modulos.CursosGrupos, AccionPermiso.Editar)]
    public async Task<IActionResult> Notas(int id, List<NotaFormItem> notas)
    {
        // Si alguna casilla trae texto que no es número, el model binding la marca como inválida.
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Alguna nota no es un número válido. Use punto para los decimales (por ejemplo, 85.5).";
            return RedirectToAction(nameof(Notas), new { id });
        }

        var resultado = await _matriculas.GuardarNotasAsync(
            id, notas.Select(n => new NotaIngresada(n.MatriculaId, n.MateriaId, n.Nota)).ToList(), UsuarioId);
        Avisar(resultado, "Notas guardadas.");
        return RedirectToAction(nameof(Notas), new { id });
    }

    // ---------- Apoyo ----------

    /// <summary>
    /// Convierte las filas del formulario en bloques de horario. Una fila vacía se ignora;
    /// una fila incompleta o con horas inválidas agrega un error al formulario.
    /// </summary>
    private List<HorarioDato> LeerHorarios(List<HorarioFilaViewModel> filas)
    {
        var horarios = new List<HorarioDato>();
        for (var i = 0; i < filas.Count; i++)
        {
            var f = filas[i];
            var vacia = f.Dia is null && string.IsNullOrWhiteSpace(f.Inicio) && string.IsNullOrWhiteSpace(f.Fin);
            if (vacia)
            {
                continue;
            }

            if (f.Dia is not DayOfWeek dia
                || !TimeOnly.TryParseExact(f.Inicio, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var inicio)
                || !TimeOnly.TryParseExact(f.Fin, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fin))
            {
                ModelState.AddModelError(string.Empty, $"Horario, fila {i + 1}: complete el día, la hora de inicio y la hora de fin.");
                continue;
            }

            horarios.Add(new HorarioDato(dia, inicio, fin));
        }

        return horarios;
    }

    /// <summary>Convierte el formulario en los datos que recibe el servicio.</summary>
    private static DatosGrupo Datos(GrupoFormViewModel m, List<HorarioDato> horarios) =>
        new(m.Codigo, m.CursoId ?? 0, m.SedeId ?? 0, m.PeriodoId ?? 0, m.CupoMaximo, horarios);

    /// <summary>Llena las listas de cursos, sedes y períodos del formulario.</summary>
    private async Task CargarOpcionesAsync(GrupoFormViewModel modelo)
    {
        modelo.Cursos = await _cursos.ActivosAsync();
        modelo.Sedes = await _estudiantes.SedesModificablesAsync();
        modelo.Periodos = (await _periodos.ActivosAsync())
            .Select(p => new SelectListItem($"{p.Nombre} ({p.FechaInicio:dd/MM/yyyy} al {p.FechaFin:dd/MM/yyyy})", p.Id.ToString()))
            .ToList();
    }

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
