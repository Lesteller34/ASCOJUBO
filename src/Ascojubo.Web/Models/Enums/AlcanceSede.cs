using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.Models.Enums;

/// <summary>
/// Hasta dónde llega un rol, en lectura o en escritura. Es un dato del rol,
/// no código: cambiarlo no requiere recompilar.
/// </summary>
public enum AlcanceSede
{
    /// <summary>No puede leer ni modificar información de ninguna sede.</summary>
    [Display(Name = "Ninguna")]
    Ninguna = 0,

    /// <summary>Solo los grupos que tiene asignados como profesor (rol Docente).</summary>
    [Display(Name = "Solo sus grupos asignados")]
    GruposPropios = 1,

    /// <summary>Solo las sedes asignadas al usuario.</summary>
    [Display(Name = "Solo sus sedes asignadas")]
    SedesAsignadas = 2,

    /// <summary>Todas las sedes registradas.</summary>
    [Display(Name = "Todas las sedes")]
    Todas = 3
}

/// <summary>Textos para mostrar las enumeraciones en pantalla.</summary>
public static class TextosEnumeraciones
{
    /// <summary>Texto del alcance por sede, por ejemplo «Todas las sedes».</summary>
    public static string Texto(this AlcanceSede alcance) => alcance switch
    {
        AlcanceSede.Ninguna => "Ninguna",
        AlcanceSede.GruposPropios => "Solo sus grupos asignados",
        AlcanceSede.SedesAsignadas => "Solo sus sedes asignadas",
        AlcanceSede.Todas => "Todas las sedes",
        _ => alcance.ToString()
    };

    /// <summary>Texto del tipo de curso, con tilde.</summary>
    public static string Texto(this TipoCurso tipo) => tipo switch
    {
        TipoCurso.Tecnico => "Técnico",
        TipoCurso.Idioma => "Idioma",
        TipoCurso.Otro => "Otro",
        _ => tipo.ToString()
    };

    /// <summary>Texto del tipo de evento de la bitácora.</summary>
    public static string Texto(this TipoEventoSeguridad tipo) => tipo switch
    {
        TipoEventoSeguridad.CreacionUsuario => "Creación de usuario",
        TipoEventoSeguridad.CambioRol => "Cambio de rol",
        TipoEventoSeguridad.CambioSede => "Cambio de sede",
        TipoEventoSeguridad.Activacion => "Activación",
        TipoEventoSeguridad.Desactivacion => "Desactivación",
        TipoEventoSeguridad.RestablecimientoContrasena => "Restablecimiento de contraseña",
        TipoEventoSeguridad.CambioContrasena => "Cambio de contraseña",
        _ => tipo.ToString()
    };
}
