using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.ViewModels;

/// <summary>Datos del formulario de inicio de sesión.</summary>
public class LoginViewModel
{
    /// <summary>Correo electrónico con que ingresa el usuario.</summary>
    [Required(ErrorMessage = "Ingrese su usuario.")]
    [Display(Name = "Usuario (correo electrónico)")]
    public string Usuario { get; set; } = string.Empty;

    /// <summary>Contraseña (solo viaja al servidor; nunca se guarda en texto).</summary>
    [Required(ErrorMessage = "Ingrese su contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>Página a la que se vuelve después de iniciar sesión.</summary>
    public string? ReturnUrl { get; set; }
}

/// <summary>Formulario obligatorio para cambiar la contraseña temporal (RF-009).</summary>
public class DefinirContrasenaViewModel
{
    /// <summary>Contraseña nueva: al menos 8 caracteres con letras y números.</summary>
    [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
    [StringLength(100, MinimumLength = ReglasContrasena.LongitudMinima, ErrorMessage = ReglasContrasena.MensajeLongitud)]
    [RegularExpression(ReglasContrasena.Patron, ErrorMessage = ReglasContrasena.MensajePatron)]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string NuevaContrasena { get; set; } = string.Empty;

    /// <summary>Repetición de la contraseña nueva, para evitar errores de digitación.</summary>
    [Required(ErrorMessage = "Confirme la nueva contraseña.")]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar nueva contraseña")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}
