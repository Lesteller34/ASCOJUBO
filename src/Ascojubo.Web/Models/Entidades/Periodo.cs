namespace Ascojubo.Web.Models.Entidades;

/// <summary>Período lectivo, por ejemplo «2027-I». Los grupos se abren por período.</summary>
public class Periodo
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }
    /// <summary>Nombre único del período.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Primer día del período.</summary>
    public DateOnly FechaInicio { get; set; }
    /// <summary>Último día del período.</summary>
    public DateOnly FechaFin { get; set; }
    /// <summary>Un período inactivo no se ofrece para grupos nuevos.</summary>
    public bool Activo { get; set; } = true;
}
