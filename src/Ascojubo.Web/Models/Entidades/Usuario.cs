using Microsoft.AspNetCore.Identity;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Usuario del sistema. El nombre de usuario es el correo electrónico.
/// La contraseña la guarda Identity como hash PBKDF2 con sal (nunca cifrado reversible).
/// </summary>
public class Usuario : IdentityUser
{
    /// <summary>Nombre completo que se muestra en el menú y en la bitácora.</summary>
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Un usuario desactivado conserva su historial, pero no puede iniciar sesión.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Verdadero cuando tiene una contraseña temporal asignada por la Administradora (RF-009).</summary>
    public bool DebeCambiarContrasena { get; set; }

    /// <summary>Verdadero cuando ya inició sesión una vez con la contraseña temporal: no se acepta una segunda vez.</summary>
    public bool ContrasenaTemporalUsada { get; set; }

    /// <summary>Fecha de creación de la cuenta.</summary>
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    /// <summary>Rol del usuario (exactamente uno).</summary>
    public ICollection<UsuarioRol> UsuarioRoles { get; set; } = new List<UsuarioRol>();
    /// <summary>Sedes asignadas al usuario.</summary>
    public ICollection<UsuarioSede> UsuarioSedes { get; set; } = new List<UsuarioSede>();
}
