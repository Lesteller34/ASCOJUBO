using Ascojubo.Web.Models.Enums;
using Microsoft.AspNetCore.Authorization;

namespace Ascojubo.Web.Authorization;

/// <summary>
/// Exige un permiso de la tabla PermisosRol. Uso:
/// <c>[Permiso(Modulos.Estudiantes, AccionPermiso.Crear)]</c>.
/// Se valida en el servidor en cada solicitud; ocultar botones en la vista es solo un complemento.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PermisoAttribute : AuthorizeAttribute
{
    /// <summary>Prefijo con que empiezan los nombres de política de permisos.</summary>
    public const string Prefijo = "Permiso:";

    /// <summary>Arma el nombre de la política, por ejemplo «Permiso:Estudiantes:Crear».</summary>
    public PermisoAttribute(string modulo, AccionPermiso accion)
    {
        Policy = $"{Prefijo}{modulo}:{accion}";
    }
}
