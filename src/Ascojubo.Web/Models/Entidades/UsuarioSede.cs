namespace Ascojubo.Web.Models.Entidades;

/// <summary>Sedes asignadas a un usuario (al menos una; exactamente una para el Administrador de Sede).</summary>
public class UsuarioSede
{
    /// <summary>Usuario.</summary>
    public string UsuarioId { get; set; } = string.Empty;
    /// <summary>Sede asignada.</summary>
    public int SedeId { get; set; }
    /// <summary>Fecha en que se asignó la sede.</summary>
    public DateTime FechaAsignacion { get; set; } = DateTime.Now;

    /// <summary>Navegación al usuario.</summary>
    public Usuario Usuario { get; set; } = null!;
    /// <summary>Navegación a la sede.</summary>
    public Sede Sede { get; set; } = null!;
}
