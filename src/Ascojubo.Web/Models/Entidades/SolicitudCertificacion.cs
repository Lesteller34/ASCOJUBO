using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Registro de cada solicitud de certificación, emitida o rechazada.
/// Permite medir el indicador del plan de pruebas: el 100 % de las solicitudes con
/// expediente incompleto debe ser rechazado.
/// </summary>
public class SolicitudCertificacion
{
    /// <summary>Identificador de la solicitud.</summary>
    public long Id { get; set; }
    /// <summary>Fecha y hora de la solicitud.</summary>
    public DateTime Fecha { get; set; } = DateTime.Now;

    /// <summary>Matrícula para la que se pidió el certificado.</summary>
    public int MatriculaId { get; set; }
    /// <summary>Navegación a la matrícula.</summary>
    public Matricula Matricula { get; set; } = null!;

    /// <summary>Usuario que hizo la solicitud.</summary>
    public string? UsuarioId { get; set; }
    /// <summary>Navegación al usuario.</summary>
    public Usuario? Usuario { get; set; }

    /// <summary>Estado del expediente al momento de la solicitud.</summary>
    public bool ExpedienteCompleto { get; set; }

    /// <summary>Emitido o rechazado.</summary>
    public ResultadoSolicitud Resultado { get; set; }

    /// <summary>Motivo del rechazo (materias pendientes, matrícula retirada…).</summary>
    public string? Motivo { get; set; }

    /// <summary>Certificado emitido (o existente) cuando la solicitud no fue rechazada.</summary>
    public int? CertificadoId { get; set; }

    // Datos para filtrar los indicadores por sede, curso y período.
    public int SedeId { get; set; }
    /// <summary>Curso del grupo, para los filtros.</summary>
    public int CursoId { get; set; }
    /// <summary>Período del grupo, para los filtros.</summary>
    public int PeriodoId { get; set; }
}
