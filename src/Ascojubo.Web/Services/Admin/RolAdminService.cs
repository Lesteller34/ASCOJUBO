using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Admin;

/// <summary>Fila de la lista de roles, con la cantidad de usuarios que lo tienen.</summary>
public sealed record RolListaItem(
    string Id, string Nombre, string? Descripcion, AlcanceSede AlcanceLectura, AlcanceSede AlcanceEscritura,
    bool SedeUnica, bool EsDelSistema, int CantidadUsuarios);

/// <summary>Mantenimiento de roles, alcances por sede y permisos por módulo.</summary>
public interface IRolAdminService
{
    /// <summary>Todos los roles con su alcance y cantidad de usuarios.</summary>
    Task<List<RolListaItem>> ListarAsync();
    /// <summary>Formulario de rol nuevo, con la matriz de permisos vacía.</summary>
    Task<RolFormViewModel> NuevoAsync();
    /// <summary>Formulario con los datos y permisos de un rol, o null si no existe.</summary>
    Task<RolFormViewModel?> ObtenerAsync(string id);
    /// <summary>Crea un rol con su alcance y sus permisos.</summary>
    Task<Resultado> CrearAsync(RolFormViewModel modelo);
    /// <summary>Actualiza un rol; el rol del sistema conserva siempre todos sus permisos.</summary>
    Task<Resultado> ActualizarAsync(RolFormViewModel modelo);
    /// <summary>Elimina un rol que no tenga usuarios y que no sea el rol del sistema.</summary>
    Task<Resultado> EliminarAsync(string id);
}

/// <summary>
/// Mantenimiento de roles y permisos (RF-003, HU 8). Los permisos son datos: un cambio aquí
/// se aplica en la siguiente solicitud de cada usuario del rol, sin recompilar.
/// </summary>
public class RolAdminService : IRolAdminService
{
    // Base de datos y administrador de roles de Identity.
    private readonly AppDbContext _db;
    private readonly RoleManager<Rol> _roles;

    /// <summary>Recibe la base de datos y el administrador de roles.</summary>
    public RolAdminService(AppDbContext db, RoleManager<Rol> roles)
    {
        _db = db;
        _roles = roles;
    }

    /// <inheritdoc />
    public async Task<List<RolListaItem>> ListarAsync() =>
        await _db.Roles.AsNoTracking()
            .OrderByDescending(r => r.EsDelSistema)
            .ThenBy(r => r.Name)
            .Select(r => new RolListaItem(
                r.Id, r.Name!, r.Descripcion, r.AlcanceLectura, r.AlcanceEscritura,
                r.SedeUnica == true, r.EsDelSistema, r.UsuarioRoles.Count))
            .ToListAsync();

    /// <inheritdoc />
    public async Task<RolFormViewModel> NuevoAsync()
    {
        var modulos = await _db.Modulos.AsNoTracking().OrderBy(m => m.Orden).ToListAsync();
        return new RolFormViewModel
        {
            AlcanceLectura = AlcanceSede.SedesAsignadas,
            AlcanceEscritura = AlcanceSede.SedesAsignadas,
            Permisos = modulos.Select(m => new PermisoFilaViewModel { ModuloId = m.Id, Clave = m.Clave, Nombre = m.Nombre }).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<RolFormViewModel?> ObtenerAsync(string id)
    {
        var rol = await _db.Roles.AsNoTracking().Include(r => r.Permisos).FirstOrDefaultAsync(r => r.Id == id);
        if (rol is null)
        {
            return null;
        }

        var modulos = await _db.Modulos.AsNoTracking().OrderBy(m => m.Orden).ToListAsync();
        return new RolFormViewModel
        {
            Id = rol.Id,
            Nombre = rol.Name ?? string.Empty,
            Descripcion = rol.Descripcion,
            AlcanceLectura = rol.AlcanceLectura,
            AlcanceEscritura = rol.AlcanceEscritura,
            SedeUnica = rol.SedeUnica == true,
            EsDelSistema = rol.EsDelSistema,
            CantidadUsuarios = await _db.UserRoles.CountAsync(ur => ur.RoleId == id),
            Permisos = modulos.Select(m =>
            {
                var p = rol.Permisos.FirstOrDefault(x => x.ModuloId == m.Id);
                return new PermisoFilaViewModel
                {
                    ModuloId = m.Id,
                    Clave = m.Clave,
                    Nombre = m.Nombre,
                    Consultar = p?.Consultar ?? false,
                    Crear = p?.Crear ?? false,
                    Editar = p?.Editar ?? false,
                    Eliminar = p?.Eliminar ?? false
                };
            }).ToList()
        };
    }

    /// <inheritdoc />
    public async Task<Resultado> CrearAsync(RolFormViewModel modelo)
    {
        var modulos = await _db.Modulos.ToDictionaryAsync(m => m.Id);
        Normalizar(modelo, modulos);

        var errores = Validar(modelo);
        if (errores.Count > 0)
        {
            return Resultado.Error(errores.ToArray());
        }

        var rol = new Rol(modelo.Nombre.Trim())
        {
            Descripcion = modelo.Descripcion?.Trim(),
            AlcanceLectura = modelo.AlcanceLectura,
            AlcanceEscritura = modelo.AlcanceEscritura,
            SedeUnica = modelo.SedeUnica,
            EsDelSistema = false
        };

        await using var transaccion = await _db.Database.BeginTransactionAsync();

        // RoleManager valida que el nombre no esté repetido.
        var creado = await _roles.CreateAsync(rol);
        if (!creado.Succeeded)
        {
            return Resultado.Error(creado.Errors.Select(e => e.Description).ToArray());
        }

        await GuardarPermisosAsync(rol.Id, modelo, modulos, esDelSistema: false);
        await _db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> ActualizarAsync(RolFormViewModel modelo)
    {
        if (string.IsNullOrEmpty(modelo.Id))
        {
            return Resultado.Error("El rol no existe.");
        }

        // Se vuelve a leer de la base de datos: no se confía en los campos ocultos del formulario.
        var rol = await _db.Roles.FirstOrDefaultAsync(r => r.Id == modelo.Id);
        if (rol is null)
        {
            return Resultado.Error("El rol no existe.");
        }

        var modulos = await _db.Modulos.ToDictionaryAsync(m => m.Id);

        if (rol.EsDelSistema)
        {
            // El rol protegido conserva siempre acceso total; solo cambia la descripción.
            rol.Descripcion = modelo.Descripcion?.Trim();
            await GuardarPermisosAsync(rol.Id, modelo, modulos, esDelSistema: true);
            await _db.SaveChangesAsync();
            return Resultado.Ok();
        }

        Normalizar(modelo, modulos);
        var errores = Validar(modelo);

        if (modelo.SedeUnica)
        {
            var sinUnaSede = await _db.UserRoles
                .Where(ur => ur.RoleId == rol.Id)
                .CountAsync(ur => ur.Usuario.UsuarioSedes.Count() != 1);
            if (sinUnaSede > 0)
            {
                errores.Add($"No se puede exigir una sola sede: {sinUnaSede} usuario(s) de este rol tienen más de una sede. Corrija primero sus sedes.");
            }
        }

        if (errores.Count > 0)
        {
            return Resultado.Error(errores.ToArray());
        }

        // El nombre no se cambia: lo usan los datos semilla y la bitácora para identificar el rol.
        rol.Descripcion = modelo.Descripcion?.Trim();
        rol.AlcanceLectura = modelo.AlcanceLectura;
        rol.AlcanceEscritura = modelo.AlcanceEscritura;
        rol.SedeUnica = modelo.SedeUnica;
        rol.ConcurrencyStamp = Guid.NewGuid().ToString();

        await GuardarPermisosAsync(rol.Id, modelo, modulos, esDelSistema: false);
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> EliminarAsync(string id)
    {
        var rol = await _db.Roles.FirstOrDefaultAsync(r => r.Id == id);
        if (rol is null)
        {
            return Resultado.Error("El rol no existe.");
        }

        if (rol.EsDelSistema)
        {
            return Resultado.Error($"El rol «{rol.Name}» es del sistema y no se puede eliminar.");
        }

        // RF-003: no se puede eliminar un rol que tenga usuarios asignados.
        var cantidad = await _db.UserRoles.CountAsync(ur => ur.RoleId == id);
        if (cantidad > 0)
        {
            return Resultado.Error($"No se puede eliminar el rol «{rol.Name}» porque tiene {cantidad} usuario(s) asignado(s).");
        }

        // Los permisos del rol se borran en cascada.
        var eliminado = await _roles.DeleteAsync(rol);
        return eliminado.Succeeded
            ? Resultado.Ok()
            : Resultado.Error(eliminado.Errors.Select(e => e.Description).ToArray());
    }

    /// <summary>
    /// Ajusta la matriz: toma la clave del módulo desde la base de datos, quita el módulo Administrador
    /// a los roles que no son del sistema (HU 8) y marca «Consultar» si hay crear, editar o eliminar.
    /// </summary>
    private static void Normalizar(RolFormViewModel modelo, IReadOnlyDictionary<int, Modulo> modulos)
    {
        modelo.Permisos = modelo.Permisos.Where(p => modulos.ContainsKey(p.ModuloId)).ToList();
        foreach (var p in modelo.Permisos)
        {
            p.Clave = modulos[p.ModuloId].Clave;
            p.Nombre = modulos[p.ModuloId].Nombre;

            if (p.Clave == Modulos.Administrador)
            {
                p.Consultar = p.Crear = p.Editar = p.Eliminar = false;
            }
            else if (p.Crear || p.Editar || p.Eliminar)
            {
                p.Consultar = true;
            }
        }
    }

    /// <summary>Valida que el alcance de modificación no supere al de consulta y que un rol que modifica tenga alcance de modificación.</summary>
    private static List<string> Validar(RolFormViewModel modelo)
    {
        var errores = new List<string>();

        if ((int)modelo.AlcanceEscritura > (int)modelo.AlcanceLectura)
        {
            errores.Add("El alcance de modificación no puede ser mayor que el alcance de consulta.");
        }

        var modifica = modelo.Permisos.Any(p => p.Crear || p.Editar || p.Eliminar);
        if (modifica && modelo.AlcanceEscritura == AlcanceSede.Ninguna)
        {
            errores.Add("El rol tiene permisos para crear, editar o eliminar, pero su alcance de modificación es «Ninguna».");
        }

        return errores;
    }

    /// <summary>Crea o actualiza la fila de permisos de cada módulo para el rol.</summary>
    private async Task GuardarPermisosAsync(
        string rolId, RolFormViewModel modelo, IReadOnlyDictionary<int, Modulo> modulos, bool esDelSistema)
    {
        var existentes = await _db.PermisosRol.Where(p => p.RolId == rolId).ToListAsync();

        foreach (var modulo in modulos.Values)
        {
            var permiso = existentes.FirstOrDefault(p => p.ModuloId == modulo.Id);
            if (permiso is null)
            {
                permiso = new PermisoRol { RolId = rolId, ModuloId = modulo.Id };
                _db.PermisosRol.Add(permiso);
            }

            if (esDelSistema)
            {
                permiso.Consultar = permiso.Crear = permiso.Editar = permiso.Eliminar = true;
                continue;
            }

            var fila = modelo.Permisos.FirstOrDefault(p => p.ModuloId == modulo.Id);
            permiso.Consultar = fila?.Consultar ?? false;
            permiso.Crear = fila?.Crear ?? false;
            permiso.Editar = fila?.Editar ?? false;
            permiso.Eliminar = fila?.Eliminar ?? false;
        }
    }
}
