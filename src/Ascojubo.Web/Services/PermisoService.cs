using System.Security.Claims;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services;

/// <summary>Consulta los permisos del rol del usuario que hizo la solicitud.</summary>
public interface IPermisoService
{
    /// <summary>¿El usuario actual tiene la acción sobre el módulo?</summary>
    Task<bool> TienePermisoAsync(string modulo, AccionPermiso accion);

    /// <summary>Módulos que el usuario actual puede consultar (para el menú y el panel).</summary>
    Task<IReadOnlyList<Modulo>> ModulosVisiblesAsync();
}

/// <summary>
/// Lee los permisos del rol del usuario desde la base de datos.
/// Es "scoped": consulta una sola vez por solicitud y reutiliza el resultado.
/// </summary>
public class PermisoService : IPermisoService
{
    // Base de datos, acceso al usuario de la solicitud y permisos ya cargados (caché por solicitud).
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    private List<PermisoRol>? _permisos;

    /// <summary>Recibe el contexto de base de datos y el acceso a la solicitud HTTP actual.</summary>
    public PermisoService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    /// <inheritdoc />
    public async Task<bool> TienePermisoAsync(string modulo, AccionPermiso accion)
    {
        var permisos = await CargarAsync();
        return permisos.Any(p => p.Modulo.Clave == modulo && PuedeUsarModulo(p) && accion switch
        {
            AccionPermiso.Consultar => p.Consultar,
            AccionPermiso.Crear => p.Crear,
            AccionPermiso.Editar => p.Editar,
            AccionPermiso.Eliminar => p.Eliminar,
            _ => false
        });
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Modulo>> ModulosVisiblesAsync()
    {
        var permisos = await CargarAsync();
        return permisos
            .Where(p => p.Consultar && PuedeUsarModulo(p))
            .Select(p => p.Modulo)
            .DistinctBy(m => m.Id)
            .OrderBy(m => m.Orden)
            .ToList();
    }

    /// <summary>
    /// HU 8: el módulo Administrador solo está disponible para el rol protegido del sistema,
    /// aunque alguien marcara ese permiso en otro rol.
    /// </summary>
    private static bool PuedeUsarModulo(PermisoRol p) =>
        p.Modulo.Clave != Modulos.Administrador || p.Rol.EsDelSistema;

    /// <summary>Carga una sola vez por solicitud los permisos del rol del usuario, con su módulo y su rol.</summary>
    private async Task<List<PermisoRol>> CargarAsync()
    {
        if (_permisos is not null)
        {
            return _permisos;
        }

        var usuarioId = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            _permisos = new List<PermisoRol>();
            return _permisos;
        }

        _permisos = await _db.UserRoles
            .Where(ur => ur.UserId == usuarioId)
            .SelectMany(ur => ur.Rol.Permisos)
            .Include(p => p.Modulo)
            .Include(p => p.Rol)
            .AsNoTracking()
            .ToListAsync();

        return _permisos;
    }
}
