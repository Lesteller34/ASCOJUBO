using Microsoft.AspNetCore.Identity;

namespace Ascojubo.Web.Seguridad;

/// <summary>Mensajes de Identity en español.</summary>
public class ErroresIdentityEs : IdentityErrorDescriber
{
    // Cada método reemplaza el mensaje en inglés de Identity por uno en español.
    /// <summary>Error genérico.</summary>
    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = "Ocurrió un error inesperado." };

    /// <summary>Dos personas guardaron el mismo registro al mismo tiempo.</summary>
    public override IdentityError ConcurrencyFailure() =>
        new() { Code = nameof(ConcurrencyFailure), Description = "Otro usuario modificó este registro. Vuelva a cargarlo e intente de nuevo." };

    /// <summary>Contraseña actual incorrecta.</summary>
    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = "La contraseña es incorrecta." };

    /// <summary>Token vencido o inválido.</summary>
    public override IdentityError InvalidToken() =>
        new() { Code = nameof(InvalidToken), Description = "La solicitud ya no es válida. Intente de nuevo." };

    /// <summary>Nombre de usuario con caracteres no permitidos.</summary>
    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = $"El usuario «{userName}» no es válido." };

    /// <summary>Correo con formato inválido.</summary>
    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = $"El correo «{email}» no es válido." };

    /// <summary>Nombre de usuario repetido.</summary>
    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = $"Ya existe un usuario «{userName}»." };

    /// <summary>Correo repetido (el correo es el usuario de ingreso).</summary>
    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = $"Ya existe un usuario con el correo «{email}»." };

    /// <summary>Nombre de rol repetido.</summary>
    public override IdentityError DuplicateRoleName(string role) =>
        new() { Code = nameof(DuplicateRoleName), Description = $"Ya existe un rol «{role}»." };

    /// <summary>Contraseña más corta que el mínimo.</summary>
    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} caracteres." };

    /// <summary>La contraseña no tiene números.</summary>
    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "La contraseña debe contener al menos un número." };

    /// <summary>La contraseña no tiene minúsculas.</summary>
    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "La contraseña debe contener al menos una minúscula." };

    /// <summary>La contraseña no tiene mayúsculas.</summary>
    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "La contraseña debe contener al menos una mayúscula." };

    /// <summary>La contraseña no tiene símbolos.</summary>
    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "La contraseña debe contener al menos un símbolo." };
}
