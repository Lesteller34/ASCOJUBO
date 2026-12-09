namespace Ascojubo.Web.ViewModels;

/// <summary>
/// Regla de contraseña de RF-009 para la validación en pantalla (navegador y servidor).
/// La validación definitiva la hace Identity con LetrasYNumerosValidator.
/// </summary>
public static class ReglasContrasena
{
    // No se usa \p{L} porque el navegador valida con expresiones de JavaScript sin el modo Unicode.
    public const string Patron = @"^(?=.*[A-Za-zÁÉÍÓÚÜÑáéíóúüñ])(?=.*\d).+$";
    // Mensajes de error que ve el usuario y largo mínimo (el mismo que se configura en Program.cs).
    public const string MensajePatron = "La contraseña debe tener letras y números.";
    public const string MensajeLongitud = "La contraseña debe tener al menos 8 caracteres.";
    public const int LongitudMinima = 8;
}
