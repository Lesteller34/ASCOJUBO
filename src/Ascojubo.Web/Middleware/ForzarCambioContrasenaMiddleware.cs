using Ascojubo.Web.Authorization;

namespace Ascojubo.Web.Middleware;

/// <summary>
/// RF-009: mientras el usuario tenga una contraseña temporal, cualquier solicitud
/// distinta de "Definir nueva contraseña" o "Cerrar sesión" se redirige a esa pantalla.
/// Se aplica en el servidor, así que escribir otra URL en el navegador no lo evita.
/// </summary>
public class ForzarCambioContrasenaMiddleware
{
    // Únicas direcciones a las que puede entrar un usuario con contraseña temporal.
    private static readonly PathString[] RutasPermitidas =
    {
        new("/Cuenta/DefinirContrasena"),
        new("/Cuenta/Logout")
    };

    // Siguiente paso de la cadena de middleware de ASP.NET Core.
    private readonly RequestDelegate _next;

    /// <summary>Recibe el siguiente middleware de la cadena (lo hace ASP.NET Core al registrar con UseMiddleware).</summary>
    public ForzarCambioContrasenaMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>Revisa cada solicitud: si el usuario debe cambiar la contraseña y la ruta no está permitida, lo redirige.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var usuario = context.User;
        var debeCambiar = usuario.Identity?.IsAuthenticated == true
                          && usuario.HasClaim(ClaimsAscojubo.DebeCambiarContrasena, "true");

        if (debeCambiar && !RutasPermitidas.Any(r =>
                context.Request.Path.StartsWithSegments(r, StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.Redirect("/Cuenta/DefinirContrasena");
            return;
        }

        await _next(context);
    }
}
