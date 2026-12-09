using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Academico;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Reportes;

/// <summary>Filtros del reporte: sede, curso y período (null = todos).</summary>
public sealed record FiltroReportes(int? SedeId, int? CursoId, int? PeriodoId);

/// <summary>Matrícula consolidada de una sede.</summary>
public sealed record FilaMatriculaSede(string Sede, int Grupos, int CupoTotal, int Activas, int Retiradas, int Aprobadas)
{
    /// <summary>Porcentaje del cupo ocupado por matrículas activas.</summary>
    public int Ocupacion => CupoTotal == 0 ? 0 : (int)Math.Round(100.0 * Activas / CupoTotal);
}

/// <summary>Un grupo en el reporte de grupos por sede.</summary>
public sealed record FilaGrupo(
    string Sede, string Codigo, string Curso, string Periodo, string? Profesor, int Matriculados, int Cupo, bool Abierto);

/// <summary>Certificados emitidos por sede y curso.</summary>
public sealed record FilaCertificados(string Sede, string Curso, int Cantidad);

/// <summary>
/// Indicador del plan de pruebas: de las solicitudes con expediente incompleto,
/// cuántas fueron rechazadas (meta: 100 %).
/// </summary>
public sealed record IndicadorCertificacion(int Solicitudes, int Emitidas, int Incompletas, int IncompletasRechazadas)
{
    /// <summary>Porcentaje de solicitudes incompletas que fueron rechazadas; null si no hubo incompletas.</summary>
    public decimal? PorcentajeRechazoIncompletas =>
        Incompletas == 0 ? null : Math.Round(100m * IncompletasRechazadas / Incompletas, 1);
}

/// <summary>Las cuatro secciones del reporte consolidado.</summary>
public sealed class ReporteConsolidado
{
    /// <summary>Matrícula por sede.</summary>
    public List<FilaMatriculaSede> MatriculaPorSede { get; init; } = new();
    /// <summary>Grupos por sede.</summary>
    public List<FilaGrupo> Grupos { get; init; } = new();
    /// <summary>Certificados emitidos por sede y curso.</summary>
    public List<FilaCertificados> Certificados { get; init; } = new();
    /// <summary>Indicador de rechazo de expedientes incompletos.</summary>
    public IndicadorCertificacion Indicador { get; init; } = new(0, 0, 0, 0);
}

/// <summary>Genera los reportes consolidados entre sedes (RF-008).</summary>
public interface IReporteService
{
    Task<ReporteConsolidado> GenerarAsync(FiltroReportes filtro);
}

/// <summary>
/// RF-008: consolidación entre sedes (matrícula por sede, grupos por sede y certificados emitidos),
/// con filtros por sede, curso y período. Los conteos se calculan en la base de datos (GROUP BY)
/// para responder rápido (RNF-004). Se respetan las sedes que el usuario puede consultar.
/// </summary>
public class ReporteService : IReporteService
{
    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public ReporteService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <inheritdoc />
    public async Task<ReporteConsolidado> GenerarAsync(FiltroReportes filtro)
    {
        var alcance = await _acceso.ObtenerAsync();

        // ---- Grupos que entran en el reporte (alcance del usuario + filtros) ----
        var grupos = GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance);
        if (filtro.SedeId is int sedeId)
        {
            grupos = grupos.Where(g => g.SedeId == sedeId);
        }

        if (filtro.CursoId is int cursoId)
        {
            grupos = grupos.Where(g => g.CursoId == cursoId);
        }

        if (filtro.PeriodoId is int periodoId)
        {
            grupos = grupos.Where(g => g.PeriodoId == periodoId);
        }

        // ---- 1. Matrícula por sede ----
        // SQL Server no permite una agregación dentro de otra (por ejemplo SUM(COUNT(...))),
        // por eso cada conteo se hace con su propio GROUP BY y se unen en memoria.
        // Son pocas filas (una por sede), así que unirlas aquí no cuesta nada.

        // 1a. Cantidad de grupos y cupo total, agrupando los grupos por sede.
        var porSede = await grupos
            .GroupBy(g => g.Sede.Nombre)
            .Select(x => new
            {
                Sede = x.Key,
                Grupos = x.Count(),
                Cupo = x.Sum(g => g.CupoMaximo)
            })
            .ToListAsync();

        // Matrículas que pertenecen a los grupos del reporte (se traduce a un IN (subconsulta)).
        var idsGrupos = grupos.Select(g => g.Id);
        var matriculasDelReporte = _db.Matriculas.AsNoTracking()
            .Where(m => idsGrupos.Contains(m.GrupoId));

        // 1b. Matrículas por sede y estado (activas, retiradas...), en una sola consulta.
        var estadosPorSede = await matriculasDelReporte
            .GroupBy(m => new { Sede = m.Grupo.Sede.Nombre, m.Estado })
            .Select(x => new { x.Key.Sede, x.Key.Estado, Cantidad = x.Count() })
            .ToListAsync();

        // 1c. Aprobadas: se usa la misma regla de aprobación de todo el sistema.
        var aprobadasPorSede = await matriculasDelReporte
            .Where(ReglasAcademicas.Aprobada)
            .GroupBy(m => m.Grupo.Sede.Nombre)
            .Select(x => new { Sede = x.Key, Cantidad = x.Count() })
            .ToListAsync();

        // Devuelve la cantidad de matrículas de una sede en un estado (0 si no hay).
        int Contar(string sede, EstadoMatricula estado) =>
            estadosPorSede.Where(e => e.Sede == sede && e.Estado == estado).Sum(e => e.Cantidad);

        // Une los tres resultados en una fila por sede.
        var matriculaPorSede = porSede
            .OrderBy(s => s.Sede)
            .Select(s => new FilaMatriculaSede(
                s.Sede, s.Grupos, s.Cupo,
                Contar(s.Sede, EstadoMatricula.Activa),
                Contar(s.Sede, EstadoMatricula.Retirada),
                aprobadasPorSede.FirstOrDefault(a => a.Sede == s.Sede)?.Cantidad ?? 0))
            .ToList();

        // ---- 2. Grupos por sede ----
        var listaGrupos = await grupos
            .OrderBy(g => g.Sede.Nombre)
            .ThenByDescending(g => g.Periodo.FechaInicio)
            .ThenBy(g => g.Codigo)
            .Select(g => new FilaGrupo(
                g.Sede.Nombre, g.Codigo, g.Curso.Nombre, g.Periodo.Nombre,
                g.Profesor != null ? g.Profesor.NombreCompleto : null,
                g.Matriculas.Count(m => m.Estado == EstadoMatricula.Activa), g.CupoMaximo, g.Activo))
            .ToListAsync();

        // ---- 3. Certificados emitidos (copia de sede, curso y período guardada al emitir) ----
        var sedesLectura = alcance.SedesLectura;
        var certificados = _db.Certificados.AsNoTracking().AsQueryable();
        if (sedesLectura is not null)
        {
            certificados = certificados.Where(c => sedesLectura.Contains(c.SedeId));
        }

        if (filtro.SedeId is int sedeCert)
        {
            certificados = certificados.Where(c => c.SedeId == sedeCert);
        }

        if (filtro.CursoId is int cursoCert)
        {
            certificados = certificados.Where(c => c.CursoId == cursoCert);
        }

        if (filtro.PeriodoId is int periodoCert)
        {
            certificados = certificados.Where(c => c.PeriodoId == periodoCert);
        }

        var porCurso = await certificados
            .GroupBy(c => new { c.Sede, c.NombreCurso })
            .Select(x => new { x.Key.Sede, x.Key.NombreCurso, Cantidad = x.Count() })
            .ToListAsync();

        // ---- 4. Indicador de solicitudes de certificación ----
        var solicitudes = _db.SolicitudesCertificacion.AsNoTracking().AsQueryable();
        if (sedesLectura is not null)
        {
            solicitudes = solicitudes.Where(x => sedesLectura.Contains(x.SedeId));
        }

        if (filtro.SedeId is int sedeSol)
        {
            solicitudes = solicitudes.Where(x => x.SedeId == sedeSol);
        }

        if (filtro.CursoId is int cursoSol)
        {
            solicitudes = solicitudes.Where(x => x.CursoId == cursoSol);
        }

        if (filtro.PeriodoId is int periodoSol)
        {
            solicitudes = solicitudes.Where(x => x.PeriodoId == periodoSol);
        }

        var indicador = new IndicadorCertificacion(
            Solicitudes: await solicitudes.CountAsync(),
            Emitidas: await solicitudes.CountAsync(s => s.Resultado == ResultadoSolicitud.Emitido),
            Incompletas: await solicitudes.CountAsync(s => !s.ExpedienteCompleto),
            IncompletasRechazadas: await solicitudes.CountAsync(s => !s.ExpedienteCompleto && s.Resultado == ResultadoSolicitud.Rechazado));

        return new ReporteConsolidado
        {
            MatriculaPorSede = matriculaPorSede,
            Grupos = listaGrupos,
            Certificados = porCurso
                .OrderBy(c => c.Sede).ThenBy(c => c.NombreCurso)
                .Select(c => new FilaCertificados(c.Sede, c.NombreCurso, c.Cantidad))
                .ToList(),
            Indicador = indicador
        };
    }
}
