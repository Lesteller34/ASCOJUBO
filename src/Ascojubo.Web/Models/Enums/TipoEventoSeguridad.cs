using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.Models.Enums;

/// <summary>Eventos que quedan registrados en la bitácora de seguridad (RF-003, RF-009).</summary>
public enum TipoEventoSeguridad
{
    /// <summary>Se creó una cuenta de usuario.</summary>
    [Display(Name = "Creación de usuario")]
    CreacionUsuario,

    /// <summary>Se cambió el rol de un usuario.</summary>
    [Display(Name = "Cambio de rol")]
    CambioRol,

    /// <summary>Se cambiaron las sedes de un usuario.</summary>
    [Display(Name = "Cambio de sede")]
    CambioSede,

    /// <summary>Se reactivó una cuenta.</summary>
    [Display(Name = "Activación")]
    Activacion,

    /// <summary>Se desactivó una cuenta.</summary>
    [Display(Name = "Desactivación")]
    Desactivacion,

    /// <summary>La Administradora asignó una contraseña temporal (RF-009).</summary>
    [Display(Name = "Restablecimiento de contraseña")]
    RestablecimientoContrasena,

    /// <summary>El usuario definió su propia contraseña.</summary>
    [Display(Name = "Cambio de contraseña")]
    CambioContrasena
}
