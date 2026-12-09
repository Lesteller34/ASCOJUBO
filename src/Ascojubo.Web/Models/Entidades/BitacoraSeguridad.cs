using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Registro de cambios de rol, de sede, de estado y de restablecimientos de contraseña
/// (RF-003 y RF-009): qué pasó, cuándo, a quién y quién lo hizo.
/// </summary>
public class BitacoraSeguridad
{
    /// <summary>Identificador del evento.</summary>
    public long Id { get; set; }
    /// <summary>Fecha y hora del evento.</summary>
    public DateTime Fecha { get; set; } = DateTime.Now;
    /// <summary>Qué tipo de cambio fue (rol, sede, contraseña, estado…).</summary>
    public TipoEventoSeguridad Tipo { get; set; }

    /// <summary>Usuario al que se le hizo el cambio.</summary>
    public string UsuarioAfectadoId { get; set; } = string.Empty;

    /// <summary>Nulo cuando el evento lo generó el sistema (por ejemplo, los datos semilla).</summary>
    public string? RealizadoPorId { get; set; }

    /// <summary>Valor antes del cambio (por ejemplo, el rol anterior).</summary>
    public string? ValorAnterior { get; set; }
    /// <summary>Valor después del cambio.</summary>
    public string? ValorNuevo { get; set; }
    /// <summary>Explicación adicional del evento.</summary>
    public string? Detalle { get; set; }

    /// <summary>Navegación al usuario afectado.</summary>
    public Usuario UsuarioAfectado { get; set; } = null!;
    /// <summary>Navegación a quien hizo el cambio (nulo si fue el sistema).</summary>
    public Usuario? RealizadoPor { get; set; }
}
