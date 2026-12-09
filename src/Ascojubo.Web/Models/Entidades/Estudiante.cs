namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Estudiante de ASCOJUBO (RF-001). Siempre pertenece a una sede de origen.
/// Se guardan solo los datos necesarios (Ley 8968: minimización de datos personales).
/// Nunca se borra: se da de baja y conserva su historial.
/// </summary>
public class Estudiante
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Cédula normalizada (sin guiones ni espacios). Única en todo el sistema.</summary>
    public string Cedula { get; set; } = string.Empty;

    /// <summary>Nombre y apellidos.</summary>
    public string NombreCompleto { get; set; } = string.Empty;
    /// <summary>Correo de contacto (opcional).</summary>
    public string? Correo { get; set; }
    /// <summary>Teléfono de contacto (opcional).</summary>
    public string? Telefono { get; set; }

    /// <summary>Sede de origen del estudiante (obligatoria).</summary>
    public int SedeId { get; set; }
    /// <summary>Navegación a la sede.</summary>
    public Sede Sede { get; set; } = null!;

    /// <summary>El estudiante (o su encargado legal) autorizó el uso de sus datos personales (Ley 8968).</summary>
    public bool ConsentimientoDatos { get; set; }
    /// <summary>Fecha en que se registró el consentimiento.</summary>
    public DateTime? FechaConsentimiento { get; set; }

    /// <summary>Falso cuando el estudiante fue dado de baja.</summary>
    public bool Activo { get; set; } = true;
    /// <summary>Fecha de registro en el sistema.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Now;
    /// <summary>Usuario que registró al estudiante.</summary>
    public string? RegistradoPorId { get; set; }
    /// <summary>Navegación al usuario que lo registró.</summary>
    public Usuario? RegistradoPor { get; set; }

    /// <summary>Fecha de la baja.</summary>
    public DateTime? FechaBaja { get; set; }
    /// <summary>Motivo de la baja.</summary>
    public string? MotivoBaja { get; set; }
    /// <summary>Usuario que dio de baja al estudiante.</summary>
    public string? BajaPorId { get; set; }
    /// <summary>Navegación al usuario que dio la baja.</summary>
    public Usuario? BajaPor { get; set; }
}
