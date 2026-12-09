using Ascojubo.Web.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Rol del sistema. Además de los permisos por módulo, define el alcance por sede
/// para lectura y para escritura.
/// </summary>
public class Rol : IdentityRole
{
    /// <summary>Constructor vacío que necesita EF Core.</summary>
    public Rol() { }

    /// <summary>Crea un rol con el nombre dado.</summary>
    public Rol(string nombre) : base(nombre) { }

    /// <summary>Descripción visible del rol.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Qué sedes puede consultar (ninguna, sus grupos, sus sedes o todas).</summary>
    public AlcanceSede AlcanceLectura { get; set; }

    /// <summary>Qué sedes puede modificar.</summary>
    public AlcanceSede AlcanceEscritura { get; set; }

    /// <summary>Rol protegido (Administradora del sistema): no se elimina ni pierde permisos.</summary>
    public bool EsDelSistema { get; set; }

    /// <summary>
    /// Verdadero si cada usuario de este rol debe tener exactamente una sede (Administrador de Sede).
    /// Nulo significa "sin configurar": los datos semilla lo completan una sola vez.
    /// </summary>
    public bool? SedeUnica { get; set; }

    /// <summary>Usuarios con este rol.</summary>
    public ICollection<UsuarioRol> UsuarioRoles { get; set; } = new List<UsuarioRol>();
    /// <summary>Permisos del rol por módulo.</summary>
    public ICollection<PermisoRol> Permisos { get; set; } = new List<PermisoRol>();
}
