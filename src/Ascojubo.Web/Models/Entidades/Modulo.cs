namespace Ascojubo.Web.Models.Entidades;

/// <summary>Módulo funcional del sistema sobre el que se otorgan permisos.</summary>
public class Modulo
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Clave estable usada en el código, por ejemplo "Estudiantes".</summary>
    public string Clave { get; set; } = string.Empty;

    /// <summary>Nombre visible, por ejemplo "Cursos y grupos".</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Posición en el menú y en el panel.</summary>
    public int Orden { get; set; }
}
