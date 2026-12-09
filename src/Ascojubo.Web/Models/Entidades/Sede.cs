namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Sede de ASCOJUBO. Las sedes son datos: agregar una sede nueva es insertar
/// una fila, sin cambiar la estructura de la base de datos (RNF-006).
/// </summary>
public class Sede
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }
    /// <summary>Nombre único de la sede.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Ubicación o dirección (opcional).</summary>
    public string? Ubicacion { get; set; }
    /// <summary>Una sede inactiva no aparece en los formularios.</summary>
    public bool Activa { get; set; } = true;

    /// <summary>Usuarios asignados a la sede.</summary>
    public ICollection<UsuarioSede> UsuarioSedes { get; set; } = new List<UsuarioSede>();
}
