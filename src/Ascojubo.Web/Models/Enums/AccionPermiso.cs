namespace Ascojubo.Web.Models.Enums;

/// <summary>Acciones que se pueden permitir por módulo (HU 8).</summary>
public enum AccionPermiso
{
    /// <summary>Ver la información del módulo.</summary>
    Consultar,
    /// <summary>Registrar información nueva.</summary>
    Crear,
    /// <summary>Modificar información existente.</summary>
    Editar,
    /// <summary>Eliminar, dar de baja o desactivar.</summary>
    Eliminar
}
