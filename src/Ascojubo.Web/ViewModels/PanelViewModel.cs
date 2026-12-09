using Ascojubo.Web.Models.Entidades;

namespace Ascojubo.Web.ViewModels;

/// <summary>Datos del panel principal.</summary>
public class PanelViewModel
{
    /// <summary>Nombre del usuario que inició sesión.</summary>
    public string NombreCompleto { get; set; } = string.Empty;
    /// <summary>Rol del usuario.</summary>
    public string Rol { get; set; } = string.Empty;
    /// <summary>Nombres de las sedes asignadas.</summary>
    public IReadOnlyList<string> Sedes { get; set; } = Array.Empty<string>();
    /// <summary>Módulos que el usuario puede consultar (tarjetas del panel).</summary>
    public IReadOnlyList<Modulo> Modulos { get; set; } = Array.Empty<Modulo>();
}
