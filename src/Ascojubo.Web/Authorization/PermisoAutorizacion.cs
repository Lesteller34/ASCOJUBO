using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Ascojubo.Web.Authorization;

/// <summary>Requisito: el rol del usuario tiene la acción indicada sobre el módulo.</summary>
public sealed record PermisoRequirement(string Modulo, AccionPermiso Accion) : IAuthorizationRequirement;

/// <summary>Consulta la tabla PermisosRol para decidir si se cumple el requisito.</summary>
public sealed class PermisoHandler : AuthorizationHandler<PermisoRequirement>
{
    // Servicio que lee los permisos del rol del usuario actual.
    private readonly IPermisoService _permisos;

    /// <summary>Recibe el servicio de permisos por inyección de dependencias.</summary>
    public PermisoHandler(IPermisoService permisos)
    {
        _permisos = permisos;
    }

    /// <summary>Aprueba el requisito solo si el usuario inició sesión y su rol tiene el permiso.</summary>
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (await _permisos.TienePermisoAsync(requirement.Modulo, requirement.Accion))
        {
            context.Succeed(requirement);
        }
    }
}

/// <summary>
/// Construye al vuelo las políticas "Permiso:{modulo}:{accion}" para no tener que
/// registrar una política por cada combinación.
/// </summary>
public sealed class PermisoPolicyProvider : IAuthorizationPolicyProvider
{
    // Proveedor estándar de ASP.NET Core, para las políticas que no son de permisos.
    private readonly DefaultAuthorizationPolicyProvider _predeterminado;

    /// <summary>Crea el proveedor estándar con las opciones de autorización configuradas en Program.cs.</summary>
    public PermisoPolicyProvider(IOptions<AuthorizationOptions> opciones)
    {
        _predeterminado = new DefaultAuthorizationPolicyProvider(opciones);
    }

    /// <summary>Política por defecto ([Authorize] sin nombre): la del proveedor estándar.</summary>
    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _predeterminado.GetDefaultPolicyAsync();

    /// <summary>Política de respaldo (exigir sesión en todo): la configurada en Program.cs.</summary>
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _predeterminado.GetFallbackPolicyAsync();

    /// <summary>Si el nombre empieza con «Permiso:», arma la política con módulo y acción; si no, usa la estándar.</summary>
    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(PermisoAttribute.Prefijo, StringComparison.Ordinal))
        {
            var partes = policyName[PermisoAttribute.Prefijo.Length..].Split(':');
            if (partes.Length == 2 && Enum.TryParse<AccionPermiso>(partes[1], out var accion))
            {
                var politica = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PermisoRequirement(partes[0], accion))
                    .Build();
                return Task.FromResult<AuthorizationPolicy?>(politica);
            }
        }

        return _predeterminado.GetPolicyAsync(policyName);
    }
}
