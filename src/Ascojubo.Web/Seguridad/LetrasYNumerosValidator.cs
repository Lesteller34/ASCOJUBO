using Ascojubo.Web.Models.Entidades;
using Microsoft.AspNetCore.Identity;

namespace Ascojubo.Web.Seguridad;

/// <summary>
/// Política de RF-009: al menos una letra y al menos un número
/// (la longitud mínima de 8 se configura en Program.cs).
/// Identity no trae una regla de "al menos una letra", por eso este validador.
/// </summary>
public class LetrasYNumerosValidator : IPasswordValidator<Usuario>
{
    /// <summary>Devuelve un error por cada regla que no se cumpla (falta una letra o falta un número).</summary>
    public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user, string? password)
    {
        password ??= string.Empty;
        var errores = new List<IdentityError>();

        if (!password.Any(char.IsLetter))
        {
            errores.Add(new IdentityError
            {
                Code = "PasswordRequiresLetter",
                Description = "La contraseña debe contener al menos una letra."
            });
        }

        if (!password.Any(char.IsDigit))
        {
            errores.Add(new IdentityError
            {
                Code = "PasswordRequiresDigit",
                Description = "La contraseña debe contener al menos un número."
            });
        }

        return Task.FromResult(errores.Count == 0
            ? IdentityResult.Success
            : IdentityResult.Failed(errores.ToArray()));
    }
}
