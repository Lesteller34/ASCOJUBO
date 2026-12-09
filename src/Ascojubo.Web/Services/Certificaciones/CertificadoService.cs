using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Academico;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Certificaciones;

/// <summary>Nota de una materia dentro del expediente (null = sin nota registrada).</summary>
public sealed record MateriaExpediente(string Materia, decimal? Nota, bool Aprobada);

/// <summary>Expediente de una matrícula: lo que se revisa antes de certificar.</summary>
public sealed record ExpedienteMatricula(
    int MatriculaId, string Curso, string CodigoCurso, string Grupo, string Sede, string Periodo,
    EstadoMatricula Estado, decimal NotaMinima, IReadOnlyList<MateriaExpediente> Materias,
    int? CertificadoId, string? Consecutivo, bool PuedeSolicitar)
{
    /// <summary>Completo = no retirado, con materias y todas aprobadas (sin materias pendientes).</summary>
    public bool Completo => Estado != EstadoMatricula.Retirada && Materias.Count > 0 && Materias.All(m => m.Aprobada);
}

/// <summary>Estudiante encontrado por cédula en la pantalla de solicitud.</summary>
public sealed record EstudianteParaCertificar(int Id, string Cedula, string NombreCompleto, string Sede, bool Activo);

/// <summary>Filtros del historial de certificados: texto, sede, curso, rango de fechas y página.</summary>
public sealed record FiltroCertificados(string? Buscar, int? SedeId, int? CursoId, DateTime? Desde, DateTime? Hasta, int Pagina);

/// <summary>Fila del historial de certificados emitidos.</summary>
public sealed record CertificadoListaItem(
    int Id, string Consecutivo, DateTime FechaEmision, string NombreEstudiante, string Cedula,
    string Curso, string Sede, string Periodo, decimal NotaFinal, string? EmitidoPor);

/// <summary>PDF listo para descargar, con su nombre de archivo.</summary>
public sealed record ArchivoCertificado(string NombreArchivo, byte[] Contenido);

/// <summary>Solicitud, emisión, historial y descarga de certificados (RF-007).</summary>
public interface ICertificadoService
{
    /// <summary>Busca un estudiante visible para el usuario por su cédula.</summary>
    Task<EstudianteParaCertificar?> BuscarEstudianteAsync(string cedula);
    /// <summary>Expedientes (matrículas con notas) del estudiante, para revisar antes de certificar.</summary>
    Task<List<ExpedienteMatricula>> ExpedientesAsync(int estudianteId);
    /// <summary>Revisa el expediente; emite el certificado si está completo o lo rechaza, y registra la solicitud.</summary>
    Task<(Resultado Resultado, int? CertificadoId)> SolicitarAsync(int matriculaId, string usuarioId);
    /// <summary>Historial paginado de certificados de las sedes que el usuario puede consultar.</summary>
    Task<Pagina<CertificadoListaItem>> HistorialAsync(FiltroCertificados filtro);
    /// <summary>PDF guardado de un certificado, o null si no existe o está fuera del alcance.</summary>
    Task<ArchivoCertificado?> DescargarAsync(int certificadoId);
}

/// <summary>
/// RF-007: el certificado se genera solo si el estudiante no tiene materias pendientes del curso.
/// Cada solicitud (emitida o rechazada) queda registrada; cada certificado queda con fecha y usuario.
/// </summary>
public class CertificadoService : ICertificadoService
{
    // Base de datos, alcance por sede del usuario y generador del PDF.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;
    private readonly IGeneradorPdfCertificado _pdf;

    /// <summary>Recibe la base de datos, el servicio de alcance y el generador de PDF.</summary>
    public CertificadoService(AppDbContext db, IAccesoSedeService acceso, IGeneradorPdfCertificado pdf)
    {
        _db = db;
        _acceso = acceso;
        _pdf = pdf;
    }

    /// <inheritdoc />
    public async Task<EstudianteParaCertificar?> BuscarEstudianteAsync(string cedula)
    {
        var normalizada = Cedulas.Normalizar(cedula);
        if (normalizada.Length == 0)
        {
            return null;
        }

        // Solo estudiantes de sedes que el usuario puede consultar.
        var sedes = (await _acceso.ObtenerAsync()).SedesLectura;
        return await _db.Estudiantes.AsNoTracking()
            .Where(e => e.Cedula == normalizada && (sedes == null || sedes.Contains(e.SedeId)))
            .Select(e => new EstudianteParaCertificar(e.Id, e.Cedula, e.NombreCompleto, e.Sede.Nombre, e.Activo))
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc />
    public async Task<List<ExpedienteMatricula>> ExpedientesAsync(int estudianteId)
    {
        var alcance = await _acceso.ObtenerAsync();

        // Matrículas del estudiante en grupos visibles para el usuario.
        var gruposVisibles = GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance).Select(g => g.Id);
        var datos = await _db.Matriculas.AsNoTracking()
            .Where(m => m.EstudianteId == estudianteId && gruposVisibles.Contains(m.GrupoId))
            .OrderByDescending(m => m.Grupo.Periodo.FechaInicio)
            .Select(m => new
            {
                m.Id, m.Estado, m.Grupo.SedeId,
                Curso = m.Grupo.Curso.Nombre, CodigoCurso = m.Grupo.Curso.Codigo, Grupo = m.Grupo.Codigo,
                Sede = m.Grupo.Sede.Nombre, Periodo = m.Grupo.Periodo.Nombre, m.Grupo.Curso.NotaMinima,
                Materias = m.Grupo.Curso.Materias.OrderBy(x => x.Orden).Select(x => new
                {
                    x.Nombre,
                    Nota = m.Calificaciones.Where(c => c.MateriaId == x.Id).Select(c => (decimal?)c.Nota).FirstOrDefault()
                }).ToList(),
                Certificado = _db.Certificados.Where(c => c.MatriculaId == m.Id).Select(c => new { c.Id, c.Consecutivo }).FirstOrDefault()
            })
            .ToListAsync();

        return datos.Select(m => new ExpedienteMatricula(
                m.Id, m.Curso, m.CodigoCurso, m.Grupo, m.Sede, m.Periodo, m.Estado, m.NotaMinima,
                m.Materias.Select(x => new MateriaExpediente(x.Nombre, x.Nota, x.Nota is decimal n && n >= m.NotaMinima)).ToList(),
                m.Certificado?.Id, m.Certificado?.Consecutivo,
                // Puede solicitar si la sede del grupo está en su alcance de modificación y aún no hay certificado.
                alcance.PuedeModificarSede(m.SedeId) && m.Certificado is null))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<(Resultado Resultado, int? CertificadoId)> SolicitarAsync(int matriculaId, string usuarioId)
    {
        var alcance = await _acceso.ObtenerAsync();

        // 1. La matrícula debe pertenecer a un grupo visible para el usuario.
        var gruposVisibles = GrupoService.FiltrarVisibles(_db.Grupos.AsNoTracking(), alcance).Select(g => g.Id);
        var m = await _db.Matriculas.AsNoTracking()
            .Where(x => x.Id == matriculaId && gruposVisibles.Contains(x.GrupoId))
            .Select(x => new
            {
                x.Id, x.Estado,
                x.Estudiante.NombreCompleto, x.Estudiante.Cedula,
                x.Grupo.SedeId, Sede = x.Grupo.Sede.Nombre,
                x.Grupo.CursoId, CodigoCurso = x.Grupo.Curso.Codigo, Curso = x.Grupo.Curso.Nombre, x.Grupo.Curso.NotaMinima,
                x.Grupo.PeriodoId, Periodo = x.Grupo.Periodo.Nombre,
                Materias = x.Grupo.Curso.Materias.OrderBy(mat => mat.Orden).Select(mat => new
                {
                    mat.Nombre,
                    Nota = x.Calificaciones.Where(c => c.MateriaId == mat.Id).Select(c => (decimal?)c.Nota).FirstOrDefault()
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (m is null)
        {
            return (Resultado.Error("La matrícula no existe."), null);
        }

        // 2. Debe poder modificar la sede del grupo (el Administrador de Sede, solo su sede).
        if (!alcance.PuedeModificarSede(m.SedeId))
        {
            return (Resultado.Error("No tiene permiso para emitir certificados de esa sede."), null);
        }

        // 3. Un solo certificado por matrícula.
        var existente = await _db.Certificados.AsNoTracking()
            .Where(c => c.MatriculaId == matriculaId)
            .Select(c => new { c.Id, c.Consecutivo })
            .FirstOrDefaultAsync();
        if (existente is not null)
        {
            return (Resultado.Error($"Esta matrícula ya tiene el certificado {existente.Consecutivo}. Puede descargarlo del historial."), existente.Id);
        }

        // 4. Revisar el expediente: materias pendientes (sin nota o con nota menor que la mínima).
        var pendientes = new List<string>();
        if (m.Estado == EstadoMatricula.Retirada)
        {
            pendientes.Add("la matrícula fue retirada");
        }

        if (m.Materias.Count == 0)
        {
            pendientes.Add("el curso no tiene materias definidas");
        }

        foreach (var materia in m.Materias)
        {
            if (materia.Nota is null)
            {
                pendientes.Add($"{materia.Nombre} (sin nota)");
            }
            else if (materia.Nota < m.NotaMinima)
            {
                pendientes.Add($"{materia.Nombre} (nota {materia.Nota:0.##}, mínima {m.NotaMinima:0.##})");
            }
        }

        // 5. Expediente incompleto: se rechaza y la solicitud queda registrada (indicador del 100 %).
        if (pendientes.Count > 0)
        {
            var motivo = "Expediente incompleto: " + string.Join("; ", pendientes) + ".";
            _db.SolicitudesCertificacion.Add(new SolicitudCertificacion
            {
                Fecha = DateTime.Now,
                MatriculaId = m.Id,
                UsuarioId = usuarioId,
                ExpedienteCompleto = false,
                Resultado = ResultadoSolicitud.Rechazado,
                Motivo = motivo,
                SedeId = m.SedeId,
                CursoId = m.CursoId,
                PeriodoId = m.PeriodoId
            });
            await _db.SaveChangesAsync();
            return (Resultado.Error($"No se puede emitir el certificado de {m.NombreCompleto}. {motivo}"), null);
        }

        // 6. Expediente completo: se emite. La nota final es el promedio de las materias.
        var notas = m.Materias.Select(x => (x.Nombre, x.Nota!.Value)).ToList();
        var notaFinal = Math.Round(notas.Average(x => x.Value), 2);
        var ahora = DateTime.Now;

        await using var transaccion = await _db.Database.BeginTransactionAsync();

        // 6a. Se guarda primero para obtener el Id, que forma el número consecutivo.
        var certificado = new Certificado
        {
            Consecutivo = $"TEMP-{Guid.NewGuid():N}",
            CodigoVerificacion = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            MatriculaId = m.Id,
            FechaEmision = ahora,
            EmitidoPorId = usuarioId,
            NombreEstudiante = m.NombreCompleto,
            Cedula = m.Cedula,
            CursoId = m.CursoId,
            CodigoCurso = m.CodigoCurso,
            NombreCurso = m.Curso,
            SedeId = m.SedeId,
            Sede = m.Sede,
            PeriodoId = m.PeriodoId,
            Periodo = m.Periodo,
            NotaFinal = notaFinal
        };
        _db.Certificados.Add(certificado);
        await _db.SaveChangesAsync();

        // 6b. Número definitivo y PDF.
        certificado.Consecutivo = $"ASC-{ahora.Year}-{certificado.Id:000000}";
        certificado.Archivo = _pdf.Generar(new DatosPdfCertificado(
            certificado.Consecutivo, certificado.CodigoVerificacion, m.NombreCompleto, m.Cedula,
            m.CodigoCurso, m.Curso, m.Sede, m.Periodo, notaFinal, notas, ahora));

        // 6c. Registro de la solicitud emitida.
        _db.SolicitudesCertificacion.Add(new SolicitudCertificacion
        {
            Fecha = ahora,
            MatriculaId = m.Id,
            UsuarioId = usuarioId,
            ExpedienteCompleto = true,
            Resultado = ResultadoSolicitud.Emitido,
            CertificadoId = certificado.Id,
            SedeId = m.SedeId,
            CursoId = m.CursoId,
            PeriodoId = m.PeriodoId
        });

        await _db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return (Resultado.Ok(), certificado.Id);
    }

    /// <inheritdoc />
    public async Task<Pagina<CertificadoListaItem>> HistorialAsync(FiltroCertificados filtro)
    {
        // Historial filtrado por las sedes que el usuario puede consultar.
        var sedes = (await _acceso.ObtenerAsync()).SedesLectura;
        var consulta = _db.Certificados.AsNoTracking().AsQueryable();
        if (sedes is not null)
        {
            consulta = consulta.Where(c => sedes.Contains(c.SedeId));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            var cedula = Cedulas.Normalizar(texto);
            consulta = consulta.Where(c => c.NombreEstudiante.Contains(texto) || c.Consecutivo.Contains(texto)
                                           || (cedula.Length > 0 && c.Cedula.Contains(cedula)));
        }

        if (filtro.SedeId is int sedeId)
        {
            consulta = consulta.Where(c => c.SedeId == sedeId);
        }

        if (filtro.CursoId is int cursoId)
        {
            consulta = consulta.Where(c => c.CursoId == cursoId);
        }

        if (filtro.Desde is DateTime desde)
        {
            var inicio = desde.Date;
            consulta = consulta.Where(c => c.FechaEmision >= inicio);
        }

        if (filtro.Hasta is DateTime hasta)
        {
            var fin = hasta.Date.AddDays(1);
            consulta = consulta.Where(c => c.FechaEmision < fin);
        }

        var pagina = Paginacion.Normalizar(filtro.Pagina);
        var total = await consulta.CountAsync();
        var items = await consulta
            .OrderByDescending(c => c.FechaEmision)
            .Skip((pagina - 1) * Paginacion.TamanoPagina)
            .Take(Paginacion.TamanoPagina)
            .Select(c => new CertificadoListaItem(
                c.Id, c.Consecutivo, c.FechaEmision, c.NombreEstudiante, c.Cedula, c.NombreCurso, c.Sede, c.Periodo,
                c.NotaFinal, c.EmitidoPor != null ? c.EmitidoPor.NombreCompleto : null))
            .ToListAsync();

        return new Pagina<CertificadoListaItem>(items, total, pagina, Paginacion.TamanoPagina);
    }

    /// <inheritdoc />
    public async Task<ArchivoCertificado?> DescargarAsync(int certificadoId)
    {
        var sedes = (await _acceso.ObtenerAsync()).SedesLectura;
        var certificado = await _db.Certificados.AsNoTracking()
            .Where(c => c.Id == certificadoId && (sedes == null || sedes.Contains(c.SedeId)))
            .Select(c => new { c.Consecutivo, c.Archivo })
            .FirstOrDefaultAsync();

        return certificado is null ? null : new ArchivoCertificado($"Certificado {certificado.Consecutivo}.pdf", certificado.Archivo);
    }
}
