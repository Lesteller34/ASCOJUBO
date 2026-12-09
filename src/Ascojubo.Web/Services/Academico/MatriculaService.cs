using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Un estudiante matriculado en un grupo, con el avance de su expediente.</summary>
public sealed record MatriculadoItem(
    int MatriculaId, int EstudianteId, string Cedula, string NombreCompleto, string SedeEstudiante,
    DateTime FechaMatricula, EstadoMatricula Estado, int NotasRegistradas, int TotalMaterias, bool Aprobado);

/// <summary>Una matrícula vista desde la ficha del estudiante.</summary>
public sealed record MatriculaEstudianteItem(
    int MatriculaId, int GrupoId, string Grupo, string Curso, string Sede, string Periodo,
    EstadoMatricula Estado, DateTime FechaMatricula, int NotasRegistradas, int TotalMaterias, bool Aprobado);

/// <summary>Nota digitada en la planilla. Null = sin nota.</summary>
public sealed record NotaIngresada(int MatriculaId, int MateriaId, decimal? Nota);

/// <summary>Planilla de notas de un grupo: filas = estudiantes, columnas = materias del curso.</summary>
public sealed class PlanillaNotas
{
    /// <summary>Id del grupo.</summary>
    public int GrupoId { get; init; }
    /// <summary>Código del grupo.</summary>
    public string Grupo { get; init; } = string.Empty;
    /// <summary>Nombre del curso.</summary>
    public string Curso { get; init; } = string.Empty;
    /// <summary>Nota mínima de aprobación de cada materia.</summary>
    public decimal NotaMinima { get; init; }
    /// <summary>Verdadero si el usuario puede guardar notas en este grupo (su sede está en su alcance de escritura).</summary>
    public bool PuedeEditar { get; init; }
    /// <summary>Materias del curso, en orden: son las columnas.</summary>
    public List<MateriaItem> Materias { get; init; } = new();
    /// <summary>Una fila por estudiante matriculado.</summary>
    public List<FilaNotas> Filas { get; init; } = new();
}

/// <summary>Fila de la planilla de notas: un estudiante y sus notas por materia.</summary>
public sealed class FilaNotas
{
    /// <summary>Matrícula del estudiante en el grupo.</summary>
    public int MatriculaId { get; init; }
    /// <summary>Cédula del estudiante.</summary>
    public string Cedula { get; init; } = string.Empty;
    /// <summary>Nombre del estudiante.</summary>
    public string NombreCompleto { get; init; } = string.Empty;
    /// <summary>Activa o retirada (las retiradas no se pueden editar).</summary>
    public EstadoMatricula Estado { get; init; }

    /// <summary>Nota por materia (clave = Id de la materia).</summary>
    public Dictionary<int, decimal> Notas { get; init; } = new();
}

/// <summary>Matrícula de estudiantes en grupos (RF-006) y registro de notas por materia.</summary>
public interface IMatriculaService
{
    /// <summary>Estudiantes matriculados en un grupo, con su avance de notas.</summary>
    Task<List<MatriculadoItem>> MatriculadosAsync(int grupoId);
    /// <summary>Matrículas de un estudiante (ficha del estudiante).</summary>
    Task<List<MatriculaEstudianteItem>> DelEstudianteAsync(int estudianteId);
    /// <summary>Matricula a un estudiante validando cupo, grupo abierto, sede y requisitos previos.</summary>
    Task<Resultado> MatricularAsync(int grupoId, int estudianteId, string usuarioId);
    /// <summary>Igual que MatricularAsync, pero buscando al estudiante por su cédula.</summary>
    Task<Resultado> MatricularPorCedulaAsync(int grupoId, string cedula, string usuarioId);
    /// <summary>Retira una matrícula activa: libera el cupo y conserva sus notas en el historial.</summary>
    Task<Resultado> RetirarAsync(int matriculaId, string usuarioId);
    /// <summary>Grupos abiertos y con cupo donde el estudiante todavía no está matriculado.</summary>
    Task<List<SelectListItem>> GruposDisponiblesParaAsync(int estudianteId);
    /// <summary>Planilla de notas del grupo, o null si el grupo no es visible.</summary>
    Task<PlanillaNotas?> PlanillaAsync(int grupoId);
    /// <summary>Guarda las notas de la planilla (0 a 100; vacía = sin nota) si el usuario puede modificar la sede.</summary>
    Task<Resultado> GuardarNotasAsync(int grupoId, IReadOnlyList<NotaIngresada> notas, string usuarioId);
}

/// <summary>
/// RF-006 (matrícula: cupo, grupo lleno y requisitos previos) y registro de notas por materia,
/// que forman el expediente que RF-007 revisa antes de emitir un certificado.
/// </summary>
public class MatriculaService : IMatriculaService
{
    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public MatriculaService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <summary>Grupo visible para el usuario (o null).</summary>
    private async Task<Grupo?> GrupoVisibleAsync(int grupoId) =>
        await GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), await _acceso.ObtenerAsync())
            .FirstOrDefaultAsync(g => g.Id == grupoId);

    /// <inheritdoc />
    public async Task<List<MatriculadoItem>> MatriculadosAsync(int grupoId)
    {
        // Solo si el usuario puede ver el grupo (el Docente, solo si es su grupo).
        if (await GrupoVisibleAsync(grupoId) is null)
        {
            return new List<MatriculadoItem>();
        }

        var datos = await _db.Matriculas.AsNoTracking()
            .Where(m => m.GrupoId == grupoId)
            .OrderBy(m => m.Estado)
            .ThenBy(m => m.Estudiante.NombreCompleto)
            .Select(m => new
            {
                m.Id, m.EstudianteId, m.Estudiante.Cedula, m.Estudiante.NombreCompleto, Sede = m.Estudiante.Sede.Nombre,
                m.FechaMatricula, m.Estado,
                Registradas = m.Calificaciones.Count(),
                Total = m.Grupo.Curso.Materias.Count(),
                Aprobadas = m.Calificaciones.Count(c => c.Nota >= m.Grupo.Curso.NotaMinima)
            })
            .ToListAsync();

        return datos.Select(m => new MatriculadoItem(
                m.Id, m.EstudianteId, m.Cedula, m.NombreCompleto, m.Sede, m.FechaMatricula, m.Estado,
                m.Registradas, m.Total, EstaAprobado(m.Estado, m.Total, m.Aprobadas)))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<List<MatriculaEstudianteItem>> DelEstudianteAsync(int estudianteId)
    {
        // La ficha del estudiante ya validó que el usuario puede verlo; aquí se listan sus matrículas.
        var datos = await _db.Matriculas.AsNoTracking()
            .Where(m => m.EstudianteId == estudianteId)
            .OrderByDescending(m => m.Grupo.Periodo.FechaInicio)
            .ThenBy(m => m.Grupo.Curso.Nombre)
            .Select(m => new
            {
                m.Id, m.GrupoId, Grupo = m.Grupo.Codigo, Curso = m.Grupo.Curso.Nombre, Sede = m.Grupo.Sede.Nombre,
                Periodo = m.Grupo.Periodo.Nombre, m.Estado, m.FechaMatricula,
                Registradas = m.Calificaciones.Count(),
                Total = m.Grupo.Curso.Materias.Count(),
                Aprobadas = m.Calificaciones.Count(c => c.Nota >= m.Grupo.Curso.NotaMinima)
            })
            .ToListAsync();

        return datos.Select(m => new MatriculaEstudianteItem(
                m.Id, m.GrupoId, m.Grupo, m.Curso, m.Sede, m.Periodo, m.Estado, m.FechaMatricula,
                m.Registradas, m.Total, EstaAprobado(m.Estado, m.Total, m.Aprobadas)))
            .ToList();
    }

    /// <summary>
    /// Aprobado = no retirado, el curso tiene materias y todas tienen nota aprobatoria.
    /// (Hay una sola calificación por materia y matrícula, así que basta comparar las cantidades.)
    /// Es el mismo criterio que <see cref="ReglasAcademicas.Aprobada"/>, calculado en memoria.
    /// </summary>
    private static bool EstaAprobado(EstadoMatricula estado, int totalMaterias, int materiasAprobadas) =>
        estado != EstadoMatricula.Retirada && totalMaterias > 0 && materiasAprobadas >= totalMaterias;

    /// <inheritdoc />
    public async Task<Resultado> MatricularPorCedulaAsync(int grupoId, string cedula, string usuarioId)
    {
        var normalizada = Cedulas.Normalizar(cedula);
        if (normalizada.Length == 0)
        {
            return Resultado.Error("Ingrese la cédula del estudiante.");
        }

        var estudianteId = await _db.Estudiantes.AsNoTracking()
            .Where(e => e.Cedula == normalizada)
            .Select(e => (int?)e.Id)
            .FirstOrDefaultAsync();

        return estudianteId is int id
            ? await MatricularAsync(grupoId, id, usuarioId)
            : Resultado.Error($"No hay ningún estudiante registrado con la cédula {normalizada}. Regístrelo primero en el módulo Estudiantes.");
    }

    /// <inheritdoc />
    public async Task<Resultado> MatricularAsync(int grupoId, int estudianteId, string usuarioId)
    {
        var alcance = await _acceso.ObtenerAsync();

        // 1. El grupo: visible, de una sede que el usuario modifica, abierto y con el período vigente.
        var grupo = await GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance)
            .Where(g => g.Id == grupoId)
            .Select(g => new
            {
                g.Id, g.Codigo, g.SedeId, g.CursoId, g.PeriodoId, g.CupoMaximo, g.Activo,
                CursoActivo = g.Curso.Activo, CursoNombre = g.Curso.Nombre, g.Periodo.FechaFin,
                Requisitos = g.Curso.Requisitos.Select(r => new { r.RequisitoCursoId, r.Requisito.Nombre }).ToList()
            })
            .FirstOrDefaultAsync();

        if (grupo is null)
        {
            return Resultado.Error("El grupo no existe.");
        }

        if (!alcance.PuedeModificarSede(grupo.SedeId))
        {
            return Resultado.Error("No tiene permiso para matricular en grupos de esa sede.");
        }

        if (!grupo.Activo)
        {
            return Resultado.Error($"El grupo {grupo.Codigo} está cerrado y no recibe matrículas.");
        }

        if (!grupo.CursoActivo)
        {
            return Resultado.Error($"El curso {grupo.CursoNombre} está inactivo.");
        }

        if (grupo.FechaFin < DateOnly.FromDateTime(DateTime.Today))
        {
            return Resultado.Error("El período del grupo ya terminó.");
        }

        // 2. El estudiante: visible para el usuario y activo. Puede ser de cualquier sede.
        var sedesLectura = alcance.SedesLectura;
        var estudiante = await _db.Estudiantes.AsNoTracking()
            .Where(e => e.Id == estudianteId && (sedesLectura == null || sedesLectura.Contains(e.SedeId)))
            .Select(e => new { e.Id, e.NombreCompleto, e.Activo })
            .FirstOrDefaultAsync();

        if (estudiante is null)
        {
            return Resultado.Error("El estudiante no existe.");
        }

        if (!estudiante.Activo)
        {
            return Resultado.Error($"{estudiante.NombreCompleto} está dado de baja. Reactívelo antes de matricularlo.");
        }

        // 3. No matricular dos veces el mismo curso en el mismo período.
        var duplicada = await _db.Matriculas.AsNoTracking()
            .Where(m => m.EstudianteId == estudianteId && m.Estado == EstadoMatricula.Activa
                        && m.Grupo.CursoId == grupo.CursoId && m.Grupo.PeriodoId == grupo.PeriodoId)
            .Select(m => m.Grupo.Codigo)
            .FirstOrDefaultAsync();

        if (duplicada is not null)
        {
            return Resultado.Error(duplicada == grupo.Codigo
                ? $"{estudiante.NombreCompleto} ya está matriculado en este grupo."
                : $"{estudiante.NombreCompleto} ya está matriculado en {grupo.CursoNombre} en este período (grupo {duplicada}).");
        }

        // 4. RF-006: requisitos previos. Cada curso requisito debe estar aprobado en alguna matrícula.
        var faltantes = new List<string>();
        foreach (var requisito in grupo.Requisitos)
        {
            var aprobado = await _db.Matriculas
                .Where(m => m.EstudianteId == estudianteId && m.Grupo.CursoId == requisito.RequisitoCursoId)
                .Where(ReglasAcademicas.Aprobada)
                .AnyAsync();

            if (!aprobado)
            {
                faltantes.Add(requisito.Nombre);
            }
        }

        if (faltantes.Count > 0)
        {
            return Resultado.Error($"{estudiante.NombreCompleto} no cumple los requisitos previos: debe aprobar antes {string.Join(", ", faltantes)}.");
        }

        // 5. Cupo. La fila del grupo se bloquea dentro de la transacción (UPDLOCK) para que dos
        //    personas no tomen el último espacio al mismo tiempo: la segunda espera y luego ve el grupo lleno.
        await using var transaccion = await _db.Database.BeginTransactionAsync();
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Grupos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {grupoId}");

        var ocupados = await _db.Matriculas.CountAsync(m => m.GrupoId == grupoId && m.Estado == EstadoMatricula.Activa);
        if (ocupados >= grupo.CupoMaximo)
        {
            return Resultado.Error($"El grupo {grupo.Codigo} está lleno ({grupo.CupoMaximo} de {grupo.CupoMaximo}). No se puede matricular.");
        }

        // 6. Registrar. Si tenía una matrícula retirada en este grupo, se reactiva (conserva sus notas).
        var anterior = await _db.Matriculas.FirstOrDefaultAsync(m => m.EstudianteId == estudianteId && m.GrupoId == grupoId);
        if (anterior is not null)
        {
            anterior.Estado = EstadoMatricula.Activa;
            anterior.FechaMatricula = DateTime.Now;
            anterior.RegistradaPorId = usuarioId;
            anterior.FechaRetiro = null;
            anterior.RetiradaPorId = null;
        }
        else
        {
            _db.Matriculas.Add(new Matricula
            {
                EstudianteId = estudianteId,
                GrupoId = grupoId,
                Estado = EstadoMatricula.Activa,
                FechaMatricula = DateTime.Now,
                RegistradaPorId = usuarioId
            });
        }

        await _db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> RetirarAsync(int matriculaId, string usuarioId)
    {
        var alcance = await _acceso.ObtenerAsync();
        var matricula = await _db.Matriculas.Include(m => m.Grupo).FirstOrDefaultAsync(m => m.Id == matriculaId);

        // Debe ser de un grupo visible y de una sede que el usuario puede modificar.
        if (matricula is null || await GrupoVisibleAsync(matricula.GrupoId) is null)
        {
            return Resultado.Error("La matrícula no existe.");
        }

        if (!alcance.PuedeModificarSede(matricula.Grupo.SedeId))
        {
            return Resultado.Error("No tiene permiso para modificar matrículas de esa sede.");
        }

        if (matricula.Estado == EstadoMatricula.Retirada)
        {
            return Resultado.Ok();
        }

        // Retirar libera el cupo; las notas registradas se conservan.
        matricula.Estado = EstadoMatricula.Retirada;
        matricula.FechaRetiro = DateTime.Now;
        matricula.RetiradaPorId = usuarioId;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <summary>Grupos abiertos, con cupo y de sedes que el usuario modifica, donde el estudiante aún no está.</summary>
    public async Task<List<SelectListItem>> GruposDisponiblesParaAsync(int estudianteId)
    {
        var alcance = await _acceso.ObtenerAsync();
        var hoy = DateOnly.FromDateTime(DateTime.Today);

        var grupos = await GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance)
            .Where(g => g.Activo && g.Curso.Activo && g.Periodo.FechaFin >= hoy
                        && !g.Matriculas.Any(m => m.EstudianteId == estudianteId && m.Estado == EstadoMatricula.Activa))
            .OrderBy(g => g.Curso.Nombre)
            .ThenBy(g => g.Codigo)
            .Select(g => new
            {
                g.Id, g.Codigo, g.SedeId, Curso = g.Curso.Nombre, Sede = g.Sede.Nombre, Periodo = g.Periodo.Nombre, g.CupoMaximo,
                Ocupados = g.Matriculas.Count(m => m.Estado == EstadoMatricula.Activa)
            })
            .ToListAsync();

        return grupos
            .Where(g => alcance.PuedeModificarSede(g.SedeId) && g.Ocupados < g.CupoMaximo)
            .Select(g => new SelectListItem(
                $"{g.Curso} — {g.Codigo} ({g.Sede}, {g.Periodo}) — {g.CupoMaximo - g.Ocupados} cupo(s)", g.Id.ToString()))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<PlanillaNotas?> PlanillaAsync(int grupoId)
    {
        var alcance = await _acceso.ObtenerAsync();
        var grupo = await GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance)
            .Where(g => g.Id == grupoId)
            .Select(g => new { g.Id, g.Codigo, g.SedeId, g.CursoId, Curso = g.Curso.Nombre, g.Curso.NotaMinima })
            .FirstOrDefaultAsync();

        if (grupo is null)
        {
            return null;
        }

        var materias = await _db.Materias.AsNoTracking()
            .Where(m => m.CursoId == grupo.CursoId)
            .OrderBy(m => m.Orden)
            .Select(m => new MateriaItem(m.Id, m.Nombre, m.Orden, false))
            .ToListAsync();

        var filas = await _db.Matriculas.AsNoTracking()
            .Where(m => m.GrupoId == grupoId)
            .OrderBy(m => m.Estado)
            .ThenBy(m => m.Estudiante.NombreCompleto)
            .Select(m => new
            {
                m.Id, m.Estudiante.Cedula, m.Estudiante.NombreCompleto, m.Estado,
                Notas = m.Calificaciones.Select(c => new { c.MateriaId, c.Nota }).ToList()
            })
            .ToListAsync();

        return new PlanillaNotas
        {
            GrupoId = grupo.Id,
            Grupo = grupo.Codigo,
            Curso = grupo.Curso,
            NotaMinima = grupo.NotaMinima,
            // El Docente solo consulta: editar exige poder modificar la sede del grupo.
            PuedeEditar = alcance.PuedeModificarSede(grupo.SedeId),
            Materias = materias,
            Filas = filas.Select(f => new FilaNotas
            {
                MatriculaId = f.Id,
                Cedula = f.Cedula,
                NombreCompleto = f.NombreCompleto,
                Estado = f.Estado,
                Notas = f.Notas.ToDictionary(n => n.MateriaId, n => n.Nota)
            }).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<Resultado> GuardarNotasAsync(int grupoId, IReadOnlyList<NotaIngresada> notas, string usuarioId)
    {
        var alcance = await _acceso.ObtenerAsync();
        var grupo = await GrupoVisibleAsync(grupoId);
        if (grupo is null)
        {
            return Resultado.Error("El grupo no existe.");
        }

        if (!alcance.PuedeModificarSede(grupo.SedeId))
        {
            return Resultado.Error("No tiene permiso para registrar notas en grupos de esa sede.");
        }

        // 1. Validar rango de cada nota (0 a 100).
        var fueraDeRango = notas.Where(n => n.Nota is < 0 or > 100).ToList();
        if (fueraDeRango.Count > 0)
        {
            return Resultado.Error("Las notas deben estar entre 0 y 100. No se guardó ningún cambio.");
        }

        // 2. Solo se aceptan matrículas ACTIVAS de este grupo y materias de su curso (no se confía en el formulario).
        var matriculasValidas = await _db.Matriculas
            .Where(m => m.GrupoId == grupoId && m.Estado == EstadoMatricula.Activa)
            .Select(m => m.Id)
            .ToListAsync();
        var materiasValidas = await _db.Materias.Where(m => m.CursoId == grupo.CursoId).Select(m => m.Id).ToListAsync();

        var existentes = await _db.Calificaciones
            .Where(c => matriculasValidas.Contains(c.MatriculaId))
            .ToListAsync();

        // 3. Insertar, actualizar o borrar (casilla vacía = sin nota).
        foreach (var n in notas.Where(n => matriculasValidas.Contains(n.MatriculaId) && materiasValidas.Contains(n.MateriaId)))
        {
            var actual = existentes.FirstOrDefault(c => c.MatriculaId == n.MatriculaId && c.MateriaId == n.MateriaId);

            if (n.Nota is null)
            {
                if (actual is not null)
                {
                    _db.Calificaciones.Remove(actual);
                }

                continue;
            }

            var nota = Math.Round(n.Nota.Value, 2);
            if (actual is null)
            {
                _db.Calificaciones.Add(new Calificacion
                {
                    MatriculaId = n.MatriculaId,
                    MateriaId = n.MateriaId,
                    Nota = nota,
                    FechaRegistro = DateTime.Now,
                    RegistradaPorId = usuarioId
                });
            }
            else if (actual.Nota != nota)
            {
                actual.Nota = nota;
                actual.FechaRegistro = DateTime.Now;
                actual.RegistradaPorId = usuarioId;
            }
        }

        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }
}
