using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Filtros de la lista de grupos: texto, período, sede, curso, abierto/cerrado y página.</summary>
public sealed record FiltroGrupos(string? Buscar, int? PeriodoId, int? SedeId, int? CursoId, bool? Abierto, int Pagina);

/// <summary>Fila de la lista de grupos, con horario en texto y matriculados contra cupo.</summary>
public sealed record GrupoListaItem(
    int Id, string Codigo, string Curso, string Sede, string Periodo, string? Profesor, string Horario,
    int Matriculados, int CupoMaximo, bool Abierto, bool PuedeModificar);

/// <summary>Ficha completa de un grupo para la pantalla de detalle.</summary>
public sealed record GrupoDetalle(
    int Id, string Codigo, int CursoId, string CursoCodigo, string Curso, decimal NotaMinima,
    int SedeId, string Sede, int PeriodoId, string Periodo, DateOnly FechaInicio, DateOnly FechaFin,
    int? ProfesorId, string? Profesor, int CupoMaximo, int Matriculados, bool Abierto,
    IReadOnlyList<HorarioDato> Horarios, bool PuedeModificar)
{
    /// <summary>Espacios libres del grupo (cupo máximo menos matrículas activas).</summary>
    public int CuposDisponibles => Math.Max(0, CupoMaximo - Matriculados);
}

/// <summary>Datos del formulario de grupo, incluidos sus bloques de horario.</summary>
public sealed record DatosGrupo(string Codigo, int CursoId, int SedeId, int PeriodoId, int CupoMaximo, IReadOnlyList<HorarioDato> Horarios);

/// <summary>
/// Resultado de asignar un profesor. Si el profesor ya alcanzó su máximo de grupos en el período,
/// la asignación no se hace hasta que el usuario confirme (RF-005: «aviso si alcanzó su máximo»).
/// </summary>
public sealed record ResultadoAsignacion(Resultado Resultado, bool RequiereConfirmacion, string? Aviso);

/// <summary>Gestión de grupos (RF-004) y asignación de profesores (RF-005), con filtro por sede en el servidor.</summary>
public interface IGrupoService
{
    /// <summary>Lista paginada de los grupos visibles para el usuario.</summary>
    Task<Pagina<GrupoListaItem>> ListarAsync(FiltroGrupos filtro);
    /// <summary>Ficha de un grupo, o null si no existe o está fuera del alcance.</summary>
    Task<GrupoDetalle?> ObtenerAsync(int id);
    /// <summary>Crea un grupo en una sede que el usuario puede modificar; devuelve el resultado y el Id creado.</summary>
    Task<(Resultado Resultado, int? Id)> CrearAsync(DatosGrupo datos);
    /// <summary>Modifica un grupo; el cupo no puede quedar por debajo de las matrículas activas.</summary>
    Task<Resultado> EditarAsync(int id, DatosGrupo datos);
    /// <summary>Abre o cierra el grupo (un grupo cerrado no recibe matrículas).</summary>
    Task<Resultado> CambiarEstadoAsync(int id, bool abierto);
    /// <summary>Asigna un profesor validando curso, sede y choque de horario; pide confirmación si supera su máximo.</summary>
    Task<ResultadoAsignacion> AsignarProfesorAsync(int grupoId, int profesorId, bool confirmarExceso);
    /// <summary>Deja el grupo sin profesor.</summary>
    Task<Resultado> QuitarProfesorAsync(int grupoId);
    /// <summary>Profesores activos que imparten el curso en la sede del grupo (para la lista desplegable).</summary>
    Task<List<SelectListItem>> ProfesoresElegiblesAsync(int grupoId);
    /// <summary>Grupos asignados a un profesor (para su ficha).</summary>
    Task<List<GrupoListaItem>> GruposDelProfesorAsync(int profesorId);
}

/// <summary>
/// RF-004 (grupos por período con sede y cupo) y RF-005 (asignación de profesores sin choque de horario).
/// La visibilidad de los grupos depende del alcance del rol:
/// todas las sedes, solo sus sedes, o solo los grupos del profesor (Docente).
/// </summary>
public class GrupoService : IGrupoService
{
    /// <summary>Cupo más alto que se acepta para un grupo.</summary>
    private const int CupoMaximoPermitido = 200;

    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public GrupoService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <summary>
    /// Filtro de lectura de grupos según el alcance del usuario. Lo usan también la matrícula y las notas.
    /// </summary>
    public static IQueryable<Grupo> FiltrarVisibles(IQueryable<Grupo> consulta, AlcanceUsuario alcance)
    {
        switch (alcance.Lectura)
        {
            case AlcanceSede.Todas:
                return consulta;

            case AlcanceSede.SedesAsignadas:
                var sedes = alcance.SedesAsignadas;
                return consulta.Where(g => sedes.Contains(g.SedeId));

            case AlcanceSede.GruposPropios:
                // Docente: solo los grupos del profesor vinculado a su cuenta. Sin vínculo, ninguno.
                var profesorId = alcance.ProfesorId ?? -1;
                return consulta.Where(g => g.ProfesorId == profesorId);

            default:
                return consulta.Where(g => false);
        }
    }

    /// <summary>Grupos que el usuario actual puede consultar.</summary>
    private async Task<IQueryable<Grupo>> VisiblesAsync() =>
        FiltrarVisibles(_db.Grupos.AsQueryable(), await _acceso.ObtenerAsync());

    /// <inheritdoc />
    public async Task<Pagina<GrupoListaItem>> ListarAsync(FiltroGrupos filtro)
    {
        var alcance = await _acceso.ObtenerAsync();
        var consulta = (await VisiblesAsync()).AsNoTracking();

        // Filtros opcionales de la pantalla.
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(g => g.Codigo.Contains(texto) || g.Curso.Nombre.Contains(texto));
        }

        if (filtro.PeriodoId is int periodoId)
        {
            consulta = consulta.Where(g => g.PeriodoId == periodoId);
        }

        if (filtro.SedeId is int sedeId)
        {
            consulta = consulta.Where(g => g.SedeId == sedeId);
        }

        if (filtro.CursoId is int cursoId)
        {
            consulta = consulta.Where(g => g.CursoId == cursoId);
        }

        if (filtro.Abierto is bool abierto)
        {
            consulta = consulta.Where(g => g.Activo == abierto);
        }

        var pagina = Paginacion.Normalizar(filtro.Pagina);
        var total = await consulta.CountAsync();
        var datos = await consulta
            .OrderByDescending(g => g.Periodo.FechaInicio)
            .ThenBy(g => g.Codigo)
            .Skip((pagina - 1) * Paginacion.TamanoPagina)
            .Take(Paginacion.TamanoPagina)
            .Select(g => new
            {
                g.Id, g.Codigo, Curso = g.Curso.Nombre, Sede = g.Sede.Nombre, g.SedeId, Periodo = g.Periodo.Nombre,
                Profesor = g.Profesor != null ? g.Profesor.NombreCompleto : null,
                Horarios = g.Horarios.Select(h => new HorarioDato(h.DiaSemana, h.HoraInicio, h.HoraFin)).ToList(),
                Matriculados = g.Matriculas.Count(m => m.Estado == EstadoMatricula.Activa),
                g.CupoMaximo, g.Activo
            })
            .ToListAsync();

        var items = datos.Select(g => new GrupoListaItem(
                g.Id, g.Codigo, g.Curso, g.Sede, g.Periodo, g.Profesor, ReglasAcademicas.TextoHorario(g.Horarios),
                g.Matriculados, g.CupoMaximo, g.Activo, alcance.PuedeModificarSede(g.SedeId)))
            .ToList();

        return new Pagina<GrupoListaItem>(items, total, pagina, Paginacion.TamanoPagina);
    }

    /// <inheritdoc />
    public async Task<GrupoDetalle?> ObtenerAsync(int id)
    {
        var alcance = await _acceso.ObtenerAsync();
        var g = await (await VisiblesAsync()).AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Codigo, x.CursoId, CursoCodigo = x.Curso.Codigo, Curso = x.Curso.Nombre, x.Curso.NotaMinima,
                x.SedeId, Sede = x.Sede.Nombre, x.PeriodoId, Periodo = x.Periodo.Nombre,
                x.Periodo.FechaInicio, x.Periodo.FechaFin, x.ProfesorId,
                Profesor = x.Profesor != null ? x.Profesor.NombreCompleto : null,
                x.CupoMaximo, x.Activo,
                Matriculados = x.Matriculas.Count(m => m.Estado == EstadoMatricula.Activa),
                Horarios = x.Horarios.Select(h => new HorarioDato(h.DiaSemana, h.HoraInicio, h.HoraFin)).ToList()
            })
            .FirstOrDefaultAsync();

        if (g is null)
        {
            return null;
        }

        return new GrupoDetalle(
            g.Id, g.Codigo, g.CursoId, g.CursoCodigo, g.Curso, g.NotaMinima, g.SedeId, g.Sede, g.PeriodoId, g.Periodo,
            g.FechaInicio, g.FechaFin, g.ProfesorId, g.Profesor, g.CupoMaximo, g.Matriculados, g.Activo,
            g.Horarios.OrderBy(h => ((int)h.Dia + 6) % 7).ThenBy(h => h.Inicio).ToList(),
            alcance.PuedeModificarSede(g.SedeId));
    }

    /// <inheritdoc />
    public async Task<(Resultado Resultado, int? Id)> CrearAsync(DatosGrupo datos)
    {
        // 1. Validaciones de RF-004: curso, sede, período, cupo y horario.
        var validacion = await ValidarAsync(datos, grupoActual: null);
        if (!validacion.Exito)
        {
            return (validacion, null);
        }

        // 2. Crear el grupo abierto, sin profesor (se asigna después, RF-005).
        var grupo = new Grupo
        {
            Codigo = datos.Codigo.Trim().ToUpperInvariant(),
            CursoId = datos.CursoId,
            SedeId = datos.SedeId,
            PeriodoId = datos.PeriodoId,
            CupoMaximo = datos.CupoMaximo,
            Activo = true
        };

        foreach (var h in datos.Horarios)
        {
            grupo.Horarios.Add(new HorarioGrupo { DiaSemana = h.Dia, HoraInicio = h.Inicio, HoraFin = h.Fin });
        }

        _db.Grupos.Add(grupo);
        await _db.SaveChangesAsync();
        return (Resultado.Ok(), grupo.Id);
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarAsync(int id, DatosGrupo datos)
    {
        var grupo = await (await VisiblesAsync())
            .Include(g => g.Horarios)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grupo is null)
        {
            return Resultado.Error("El grupo no existe.");
        }

        var validacion = await ValidarAsync(datos, grupo);
        if (!validacion.Exito)
        {
            return validacion;
        }

        // Si el grupo ya tiene profesor, el nuevo horario o período no puede chocar con sus otros grupos.
        if (grupo.ProfesorId is int profesorId)
        {
            var periodo = await _db.Periodos.AsNoTracking().FirstAsync(p => p.Id == datos.PeriodoId);
            var choque = await BuscarChoqueAsync(profesorId, grupo.Id, periodo, datos.Horarios);
            if (choque is not null)
            {
                return Resultado.Error($"El profesor asignado tendría un {choque} Cambie el horario o quite primero al profesor.");
            }
        }

        grupo.Codigo = datos.Codigo.Trim().ToUpperInvariant();
        grupo.CursoId = datos.CursoId;
        grupo.SedeId = datos.SedeId;
        grupo.PeriodoId = datos.PeriodoId;
        grupo.CupoMaximo = datos.CupoMaximo;

        // El horario se reemplaza completo.
        _db.HorariosGrupo.RemoveRange(grupo.Horarios);
        foreach (var h in datos.Horarios)
        {
            _db.HorariosGrupo.Add(new HorarioGrupo { GrupoId = grupo.Id, DiaSemana = h.Dia, HoraInicio = h.Inicio, HoraFin = h.Fin });
        }

        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarEstadoAsync(int id, bool abierto)
    {
        var grupo = await (await VisiblesAsync()).FirstOrDefaultAsync(g => g.Id == id);
        if (grupo is null)
        {
            return Resultado.Error("El grupo no existe.");
        }

        if (!(await _acceso.ObtenerAsync()).PuedeModificarSede(grupo.SedeId))
        {
            return Resultado.Error("No tiene permiso para modificar grupos de esa sede.");
        }

        // Cerrado = no recibe matrículas nuevas. Las notas se pueden seguir registrando.
        grupo.Activo = abierto;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<ResultadoAsignacion> AsignarProfesorAsync(int grupoId, int profesorId, bool confirmarExceso)
    {
        ResultadoAsignacion Error(string mensaje) => new(Resultado.Error(mensaje), false, null);

        // 1. El grupo debe existir, ser visible y de una sede que el usuario puede modificar.
        var grupo = await (await VisiblesAsync())
            .Include(g => g.Periodo)
            .Include(g => g.Curso)
            .Include(g => g.Horarios)
            .FirstOrDefaultAsync(g => g.Id == grupoId);

        if (grupo is null)
        {
            return Error("El grupo no existe.");
        }

        if (!(await _acceso.ObtenerAsync()).PuedeModificarSede(grupo.SedeId))
        {
            return Error("No tiene permiso para modificar grupos de esa sede.");
        }

        // 2. El profesor debe estar activo, impartir el curso y trabajar en la sede del grupo.
        var profesor = await _db.Profesores.AsNoTracking()
            .Where(p => p.Id == profesorId)
            .Select(p => new
            {
                p.NombreCompleto, p.Activo, p.MaxGrupos,
                ImparteCurso = p.Cursos.Any(c => c.CursoId == grupo.CursoId),
                TrabajaEnSede = p.Sedes.Any(s => s.SedeId == grupo.SedeId)
            })
            .FirstOrDefaultAsync();

        if (profesor is null || !profesor.Activo)
        {
            return Error("Seleccione un profesor activo.");
        }

        if (!profesor.ImparteCurso)
        {
            return Error($"{profesor.NombreCompleto} no tiene asociado el curso {grupo.Curso.Nombre}. Agréguelo en su ficha de profesor.");
        }

        if (!profesor.TrabajaEnSede)
        {
            return Error($"{profesor.NombreCompleto} no imparte en la sede de este grupo. Agréguela en su ficha de profesor.");
        }

        // 3. RF-005: un profesor no puede tener dos grupos en el mismo horario (en cualquier sede).
        var horarios = grupo.Horarios.Select(h => new HorarioDato(h.DiaSemana, h.HoraInicio, h.HoraFin)).ToList();
        var choque = await BuscarChoqueAsync(profesorId, grupo.Id, grupo.Periodo, horarios);
        if (choque is not null)
        {
            return Error($"No se puede asignar: {profesor.NombreCompleto} tiene un {choque}");
        }

        // 4. RF-005: aviso si ya alcanzó su máximo de grupos en el período (se puede confirmar).
        var gruposEnPeriodo = await _db.Grupos.CountAsync(g =>
            g.ProfesorId == profesorId && g.PeriodoId == grupo.PeriodoId && g.Activo && g.Id != grupo.Id);

        if (gruposEnPeriodo >= profesor.MaxGrupos && !confirmarExceso)
        {
            return new ResultadoAsignacion(Resultado.Ok(), RequiereConfirmacion: true,
                Aviso: $"{profesor.NombreCompleto} ya tiene {gruposEnPeriodo} grupo(s) en el período {grupo.Periodo.Nombre} " +
                       $"y su máximo es {profesor.MaxGrupos}. ¿Desea asignarlo de todos modos?");
        }

        // 5. Asignar.
        grupo.ProfesorId = profesorId;
        await _db.SaveChangesAsync();

        var aviso = gruposEnPeriodo >= profesor.MaxGrupos
            ? $"Asignado por encima del máximo: {profesor.NombreCompleto} queda con {gruposEnPeriodo + 1} grupos (máximo {profesor.MaxGrupos})."
            : null;
        return new ResultadoAsignacion(Resultado.Ok(), false, aviso);
    }

    /// <inheritdoc />
    public async Task<Resultado> QuitarProfesorAsync(int grupoId)
    {
        var grupo = await (await VisiblesAsync()).FirstOrDefaultAsync(g => g.Id == grupoId);
        if (grupo is null)
        {
            return Resultado.Error("El grupo no existe.");
        }

        if (!(await _acceso.ObtenerAsync()).PuedeModificarSede(grupo.SedeId))
        {
            return Resultado.Error("No tiene permiso para modificar grupos de esa sede.");
        }

        grupo.ProfesorId = null;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <summary>Profesores activos que imparten el curso del grupo y trabajan en su sede.</summary>
    public async Task<List<SelectListItem>> ProfesoresElegiblesAsync(int grupoId)
    {
        var grupo = await _db.Grupos.AsNoTracking()
            .Where(g => g.Id == grupoId)
            .Select(g => new { g.CursoId, g.SedeId, g.PeriodoId })
            .FirstOrDefaultAsync();

        if (grupo is null)
        {
            return new List<SelectListItem>();
        }

        var profesores = await _db.Profesores.AsNoTracking()
            .Where(p => p.Activo
                        && p.Cursos.Any(c => c.CursoId == grupo.CursoId)
                        && p.Sedes.Any(s => s.SedeId == grupo.SedeId))
            .OrderBy(p => p.NombreCompleto)
            .Select(p => new
            {
                p.Id, p.NombreCompleto, p.MaxGrupos,
                Grupos = _db.Grupos.Count(g => g.ProfesorId == p.Id && g.PeriodoId == grupo.PeriodoId && g.Activo)
            })
            .ToListAsync();

        // Se muestra cuántos grupos lleva en el período para que el usuario lo vea antes de elegir.
        return profesores
            .Select(p => new SelectListItem($"{p.NombreCompleto} ({p.Grupos} de {p.MaxGrupos} grupos en el período)", p.Id.ToString()))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<GrupoListaItem>> GruposDelProfesorAsync(int profesorId)
    {
        var alcance = await _acceso.ObtenerAsync();
        var datos = await (await VisiblesAsync()).AsNoTracking()
            .Where(g => g.ProfesorId == profesorId)
            .OrderByDescending(g => g.Periodo.FechaInicio)
            .ThenBy(g => g.Codigo)
            .Select(g => new
            {
                g.Id, g.Codigo, Curso = g.Curso.Nombre, Sede = g.Sede.Nombre, g.SedeId, Periodo = g.Periodo.Nombre,
                Horarios = g.Horarios.Select(h => new HorarioDato(h.DiaSemana, h.HoraInicio, h.HoraFin)).ToList(),
                Matriculados = g.Matriculas.Count(m => m.Estado == EstadoMatricula.Activa),
                g.CupoMaximo, g.Activo
            })
            .ToListAsync();

        return datos.Select(g => new GrupoListaItem(
                g.Id, g.Codigo, g.Curso, g.Sede, g.Periodo, null, ReglasAcademicas.TextoHorario(g.Horarios),
                g.Matriculados, g.CupoMaximo, g.Activo, alcance.PuedeModificarSede(g.SedeId)))
            .ToList();
    }

    /// <summary>
    /// Busca otro grupo del profesor, en un período que se traslape, con un bloque de horario que choque.
    /// Devuelve la descripción del choque o null si no hay. Revisa todas las sedes.
    /// </summary>
    private async Task<string?> BuscarChoqueAsync(int profesorId, int grupoId, Periodo periodo, IReadOnlyList<HorarioDato> horarios)
    {
        var otros = await _db.Grupos.AsNoTracking()
            .Where(g => g.ProfesorId == profesorId && g.Id != grupoId && g.Activo
                        && g.Periodo.FechaInicio <= periodo.FechaFin && periodo.FechaInicio <= g.Periodo.FechaFin)
            .Select(g => new
            {
                g.Codigo, Sede = g.Sede.Nombre,
                Horarios = g.Horarios.Select(h => new HorarioDato(h.DiaSemana, h.HoraInicio, h.HoraFin)).ToList()
            })
            .ToListAsync();

        foreach (var otro in otros)
        {
            foreach (var existente in otro.Horarios)
            {
                if (horarios.Any(nuevo => ReglasAcademicas.Chocan(nuevo, existente)))
                {
                    return $"choque de horario con el grupo {otro.Codigo} ({otro.Sede}): " +
                           $"{ReglasAcademicas.NombreDia(existente.Dia)} {existente.Inicio:HH\\:mm}-{existente.Fin:HH\\:mm}.";
                }
            }
        }

        return null;
    }

    /// <summary>Condiciones de aceptación de RF-004.</summary>
    private async Task<Resultado> ValidarAsync(DatosGrupo datos, Grupo? grupoActual)
    {
        var resultado = new Resultado();
        var alcance = await _acceso.ObtenerAsync();
        var codigo = (datos.Codigo ?? string.Empty).Trim().ToUpperInvariant();

        // Código único dentro del período.
        if (codigo.Length is < 2 or > 30)
        {
            resultado.Errores.Add("El código del grupo debe tener entre 2 y 30 caracteres.");
        }
        else if (await _db.Grupos.AnyAsync(g => g.PeriodoId == datos.PeriodoId && g.Codigo == codigo && g.Id != (grupoActual != null ? grupoActual.Id : 0)))
        {
            resultado.Errores.Add($"Ya existe un grupo {codigo} en ese período.");
        }

        // No hay grupo sin curso (activo), sede y período.
        if (!await _db.Cursos.AnyAsync(c => c.Id == datos.CursoId && c.Activo))
        {
            resultado.Errores.Add("Seleccione un curso activo.");
        }

        if (!await _db.Sedes.AnyAsync(s => s.Id == datos.SedeId && s.Activa))
        {
            resultado.Errores.Add("Seleccione la sede del grupo.");
        }
        else if (!alcance.PuedeModificarSede(datos.SedeId)
                 || (grupoActual is not null && !alcance.PuedeModificarSede(grupoActual.SedeId)))
        {
            resultado.Errores.Add("No tiene permiso para administrar grupos de esa sede.");
        }

        if (!await _db.Periodos.AnyAsync(p => p.Id == datos.PeriodoId))
        {
            resultado.Errores.Add("Seleccione el período.");
        }

        // Cupo: positivo y nunca menor que las matrículas activas (no se puede superar el cupo).
        if (datos.CupoMaximo is < 1 or > CupoMaximoPermitido)
        {
            resultado.Errores.Add($"El cupo máximo debe estar entre 1 y {CupoMaximoPermitido}.");
        }
        else if (grupoActual is not null)
        {
            var activas = await _db.Matriculas.CountAsync(m => m.GrupoId == grupoActual.Id && m.Estado == EstadoMatricula.Activa);
            if (datos.CupoMaximo < activas)
            {
                resultado.Errores.Add($"El cupo no puede ser menor que los {activas} estudiantes ya matriculados.");
            }

            // Con estudiantes matriculados no se cambia el curso ni la sede (cambiaría su expediente).
            if (activas > 0 && (datos.CursoId != grupoActual.CursoId || datos.SedeId != grupoActual.SedeId))
            {
                resultado.Errores.Add("El grupo ya tiene estudiantes matriculados: no se puede cambiar el curso ni la sede.");
            }
        }

        // Horario: al menos un bloque, hora de inicio antes que la de fin y sin bloques que se crucen entre sí.
        if (datos.Horarios.Count == 0)
        {
            resultado.Errores.Add("Indique al menos un día y horario del grupo.");
        }

        if (datos.Horarios.Any(h => h.Inicio >= h.Fin))
        {
            resultado.Errores.Add("En cada horario, la hora de inicio debe ser anterior a la hora de fin.");
        }

        for (var i = 0; i < datos.Horarios.Count; i++)
        {
            for (var j = i + 1; j < datos.Horarios.Count; j++)
            {
                if (ReglasAcademicas.Chocan(datos.Horarios[i], datos.Horarios[j]))
                {
                    resultado.Errores.Add("Hay dos bloques del horario que se cruzan entre sí.");
                    i = datos.Horarios.Count;
                    break;
                }
            }
        }

        return resultado;
    }
}
