using System.Security.Claims;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services;

/// <summary>
/// Alcance por sede del usuario actual. Los módulos siguientes lo usan para filtrar
/// las consultas (lectura) y para validar en el servidor cada creación o edición (escritura).
/// </summary>
public sealed record AlcanceUsuario(
    string? UsuarioId,
    AlcanceSede Lectura,
    AlcanceSede Escritura,
    IReadOnlyList<int> SedesAsignadas,
    int? ProfesorId = null)
{
    /// <summary>Alcance vacío para quien no inició sesión: no lee ni modifica ninguna sede.</summary>
    public static readonly AlcanceUsuario Anonimo =
        new(null, AlcanceSede.Ninguna, AlcanceSede.Ninguna, Array.Empty<int>());

    /// <summary>Sedes que puede consultar: null = todas; lista vacía = ninguna.</summary>
    public IReadOnlyList<int>? SedesLectura => Lista(Lectura);

    /// <summary>Sedes que puede modificar: null = todas; lista vacía = ninguna.</summary>
    public IReadOnlyList<int>? SedesEscritura => Lista(Escritura);

    /// <summary>Puede modificar información común a todas las sedes (por ejemplo, el catálogo de cursos).</summary>
    public bool EscrituraGlobal => Escritura == AlcanceSede.Todas;

    /// <summary>¿Puede consultar la información de esta sede?</summary>
    public bool PuedeLeerSede(int sedeId) => Cubre(Lectura, sedeId);

    /// <summary>¿Puede crear o modificar información de esta sede?</summary>
    public bool PuedeModificarSede(int sedeId) => Cubre(Escritura, sedeId);

    /// <summary>Traduce el alcance a lista de sedes: null = todas, vacía = ninguna.</summary>
    private IReadOnlyList<int>? Lista(AlcanceSede alcance) => alcance switch
    {
        AlcanceSede.Todas => null,
        AlcanceSede.SedesAsignadas => SedesAsignadas,
        _ => Array.Empty<int>()
    };

    /// <summary>Indica si el alcance incluye la sede dada.</summary>
    private bool Cubre(AlcanceSede alcance, int sedeId) => alcance switch
    {
        AlcanceSede.Todas => true,
        AlcanceSede.SedesAsignadas => SedesAsignadas.Contains(sedeId),
        _ => false
    };
}

/// <summary>Calcula el alcance por sede del usuario actual (filtro de sedes en el servidor).</summary>
public interface IAccesoSedeService
{
    /// <summary>Devuelve el alcance del usuario actual; se calcula una vez por solicitud.</summary>
    Task<AlcanceUsuario> ObtenerAsync();
}

/// <summary>Lee el rol, las sedes asignadas y, si es Docente, el profesor vinculado a la cuenta.</summary>
public class AccesoSedeService : IAccesoSedeService
{
    // Base de datos, acceso al usuario de la solicitud y alcance ya calculado (caché por solicitud).
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;
    private AlcanceUsuario? _alcance;

    /// <summary>Recibe el contexto de base de datos y el acceso a la solicitud HTTP actual.</summary>
    public AccesoSedeService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    /// <inheritdoc />
    public async Task<AlcanceUsuario> ObtenerAsync()
    {
        if (_alcance is not null)
        {
            return _alcance;
        }

        var usuarioId = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            _alcance = AlcanceUsuario.Anonimo;
            return _alcance;
        }

        var rol = await _db.UserRoles
            .Where(ur => ur.UserId == usuarioId)
            .Select(ur => new { ur.Rol.AlcanceLectura, ur.Rol.AlcanceEscritura })
            .FirstOrDefaultAsync();

        var sedes = await _db.UsuarioSedes
            .Where(us => us.UsuarioId == usuarioId)
            .Select(us => us.SedeId)
            .ToListAsync();

        // Rol Docente: su alcance son los grupos del profesor vinculado a su cuenta.
        int? profesorId = null;
        if (rol?.AlcanceLectura == AlcanceSede.GruposPropios)
        {
            profesorId = await _db.Profesores
                .Where(p => p.UsuarioId == usuarioId && p.Activo)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync();
        }

        _alcance = rol is null
            ? AlcanceUsuario.Anonimo
            : new AlcanceUsuario(usuarioId, rol.AlcanceLectura, rol.AlcanceEscritura, sedes, profesorId);

        return _alcance;
    }
}
