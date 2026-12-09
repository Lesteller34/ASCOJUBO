using Microsoft.AspNetCore.Identity;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Relación usuario-rol de Identity, ampliada con la fecha de asignación
/// (se muestra en la consulta de usuarios por rol, HU 9).
/// </summary>
public class UsuarioRol : IdentityUserRole<string>
{
    /// <summary>Fecha en que se asignó el rol.</summary>
    public DateTime FechaAsignacion { get; set; } = DateTime.Now;

    /// <summary>Navegación al usuario.</summary>
    public Usuario Usuario { get; set; } = null!;
    /// <summary>Navegación al rol.</summary>
    public Rol Rol { get; set; } = null!;
}
