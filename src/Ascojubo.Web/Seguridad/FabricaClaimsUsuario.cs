using System.Security.Claims;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Ascojubo.Web.Seguridad;

/// <summary>
/// Agrega a la sesión el nombre completo y la marca de "debe cambiar contraseña",
/// para no consultar la base de datos en cada solicitud.
/// Identity vuelve a generar estos claims cada vez que valida el security stamp.
/// </summary>
public class FabricaClaimsUsuario : UserClaimsPrincipalFactory<Usuario, Rol>
{
    /// <summary>Pasa a la clase base de Identity los administradores de usuarios y roles.</summary>
    public FabricaClaimsUsuario(
        UserManager<Usuario> userManager,
        RoleManager<Rol> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    /// <summary>Genera los claims estándar y agrega el nombre completo y, si aplica, la marca de cambio obligatorio.</summary>
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario user)
    {
        var identidad = await base.GenerateClaimsAsync(user);
        identidad.AddClaim(new Claim(ClaimsAscojubo.NombreCompleto, user.NombreCompleto));

        if (user.DebeCambiarContrasena)
        {
            identidad.AddClaim(new Claim(ClaimsAscojubo.DebeCambiarContrasena, "true"));
        }

        return identidad;
    }
}
