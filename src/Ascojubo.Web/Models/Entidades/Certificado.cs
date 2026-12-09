namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Certificado de aprobación emitido (RF-007). Guarda una copia de los datos impresos y el PDF,
/// para que una reimpresión sea idéntica aunque después cambie algún dato del estudiante o del curso.
/// Hay como máximo un certificado por matrícula.
/// </summary>
public class Certificado
{
    /// <summary>Identificador interno; también forma el consecutivo.</summary>
    public int Id { get; set; }

    /// <summary>Número visible, por ejemplo «ASC-2027-000015».</summary>
    public string Consecutivo { get; set; } = string.Empty;

    /// <summary>Código corto impreso en el PDF para comprobar su autenticidad.</summary>
    public string CodigoVerificacion { get; set; } = string.Empty;

    /// <summary>Matrícula certificada (una sola vez por matrícula).</summary>
    public int MatriculaId { get; set; }
    /// <summary>Navegación a la matrícula.</summary>
    public Matricula Matricula { get; set; } = null!;

    /// <summary>Fecha y hora de emisión.</summary>
    public DateTime FechaEmision { get; set; } = DateTime.Now;
    /// <summary>Usuario que emitió el certificado.</summary>
    public string? EmitidoPorId { get; set; }
    /// <summary>Navegación al usuario que emitió.</summary>
    public Usuario? EmitidoPor { get; set; }

    // ---- Copia de los datos al momento de emitir (también sirve para los reportes) ----
    /// <summary>Nombre del estudiante tal como se imprimió.</summary>
    public string NombreEstudiante { get; set; } = string.Empty;
    /// <summary>Cédula del estudiante tal como se imprimió.</summary>
    public string Cedula { get; set; } = string.Empty;
    /// <summary>Curso certificado (para filtrar reportes).</summary>
    public int CursoId { get; set; }
    /// <summary>Código del curso impreso.</summary>
    public string CodigoCurso { get; set; } = string.Empty;
    /// <summary>Nombre del curso impreso.</summary>
    public string NombreCurso { get; set; } = string.Empty;
    /// <summary>Sede del grupo (para filtrar reportes).</summary>
    public int SedeId { get; set; }
    /// <summary>Nombre de la sede impreso.</summary>
    public string Sede { get; set; } = string.Empty;
    /// <summary>Período del grupo (para filtrar reportes).</summary>
    public int PeriodoId { get; set; }
    /// <summary>Nombre del período impreso.</summary>
    public string Periodo { get; set; } = string.Empty;
    /// <summary>Promedio de las notas de las materias.</summary>
    public decimal NotaFinal { get; set; }

    /// <summary>El PDF generado.</summary>
    public byte[] Archivo { get; set; } = Array.Empty<byte>();
}
