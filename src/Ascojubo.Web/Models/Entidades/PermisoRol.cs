namespace Ascojubo.Web.Models.Entidades;

/// <summary>Permisos de un rol sobre un módulo, por acción (HU 8).</summary>
public class PermisoRol
{
    /// <summary>Rol al que se da el permiso.</summary>
    public string RolId { get; set; } = string.Empty;
    /// <summary>Módulo sobre el que se da el permiso.</summary>
    public int ModuloId { get; set; }

    /// <summary>Puede ver la información del módulo.</summary>
    public bool Consultar { get; set; }
    /// <summary>Puede crear registros.</summary>
    public bool Crear { get; set; }
    /// <summary>Puede modificar registros.</summary>
    public bool Editar { get; set; }
    /// <summary>Puede eliminar o desactivar registros.</summary>
    public bool Eliminar { get; set; }

    /// <summary>Navegación al rol.</summary>
    public Rol Rol { get; set; } = null!;
    /// <summary>Navegación al módulo.</summary>
    public Modulo Modulo { get; set; } = null!;
}
