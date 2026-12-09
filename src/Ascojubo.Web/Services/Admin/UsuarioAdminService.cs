using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Admin;

/// <summary>Filtros de la lista de usuarios: texto, rol, sede y estado.</summary>
public sealed record FiltroUsuarios(string? Buscar, string? RolId, int? SedeId, bool? Activo);

/// <summary>Fila de la lista de usuarios.</summary>
public sealed record UsuarioListaItem(
    string Id, string NombreCompleto, string Correo, string Rol, string Sedes,
    bool Activo, bool Bloqueado, bool DebeCambiarContrasena);

/// <summary>Ficha de un usuario con su rol, sedes y estado.</summary>
public sealed record UsuarioDetalle(
    string Id, string NombreCompleto, string Correo, string? RolId, string Rol,
    IReadOnlyList<int> SedeIds, string Sedes, bool Activo, bool Bloqueado,
    bool DebeCambiarContrasena, DateTime FechaCreacion);

/// <summary>Datos para crear un usuario, con su contraseña temporal.</summary>
public sealed record DatosNuevoUsuario(
    string NombreCompleto, string Correo, string RolId, IReadOnlyCollection<int> SedeIds, string ContrasenaTemporal);

/// <summary>Fila de la consulta de usuarios por rol, con la fecha en que se asignó el rol.</summary>
public sealed record UsuarioPorRolItem(
    string NombreCompleto, string Correo, string Sedes, bool Activo, DateTime FechaAsignacion);

/// <summary>Administración de cuentas de usuario (RF-003) y restablecimiento de contraseñas (RF-009).</summary>
public interface IUsuarioAdminService
{
    /// <summary>Usuarios con los filtros aplicados.</summary>
    Task<List<UsuarioListaItem>> ListarAsync(FiltroUsuarios filtro);
    /// <summary>Ficha de un usuario, o null si no existe.</summary>
    Task<UsuarioDetalle?> ObtenerAsync(string id);
    /// <summary>Crea una cuenta con un rol, sus sedes y una contraseña temporal que debe cambiar al entrar.</summary>
    Task<Resultado> CrearAsync(DatosNuevoUsuario datos, string adminId);
    /// <summary>Cambia el nombre y el correo (el correo es también el usuario de ingreso).</summary>
    Task<Resultado> EditarDatosAsync(string id, string nombreCompleto, string correo);
    /// <summary>Cambia el rol y las sedes del usuario y lo registra en la bitácora.</summary>
    Task<Resultado> AsignarRolSedesAsync(string id, string rolId, IReadOnlyCollection<int> sedeIds, string adminId);
    /// <summary>Activa o desactiva la cuenta; nunca deja el sistema sin una Administradora activa.</summary>
    Task<Resultado> CambiarEstadoAsync(string id, bool activo, string adminId);
    /// <summary>Asigna una contraseña temporal de un solo uso y obliga a cambiarla (RF-009).</summary>
    Task<Resultado> RestablecerContrasenaAsync(string id, string contrasenaTemporal, string adminId);
    /// <summary>Usuarios de un rol, opcionalmente filtrados por sede (HU 9).</summary>
    Task<List<UsuarioPorRolItem>> UsuariosPorRolAsync(string rolId, int? sedeId);
}

/// <summary>
/// Reglas de RF-003 (usuarios, roles y sedes) y RF-009 (restablecimiento de contraseña).
/// Todo cambio de rol, sede, estado o contraseña queda en la bitácora de seguridad.
/// </summary>
public class UsuarioAdminService : IUsuarioAdminService
{
    // Base de datos, administrador de usuarios de Identity y bitácora de seguridad.
    private readonly AppDbContext _db;
    private readonly UserManager<Usuario> _usuarios;
    private readonly IBitacoraService _bitacora;

    /// <summary>Recibe la base de datos, el administrador de usuarios y la bitácora.</summary>
    public UsuarioAdminService(AppDbContext db, UserManager<Usuario> usuarios, IBitacoraService bitacora)
    {
        _db = db;
        _usuarios = usuarios;
        _bitacora = bitacora;
    }

    /// <inheritdoc />
    public async Task<List<UsuarioListaItem>> ListarAsync(FiltroUsuarios filtro)
    {
        var consulta = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(u => u.NombreCompleto.Contains(texto) || u.Email!.Contains(texto));
        }

        if (!string.IsNullOrEmpty(filtro.RolId))
        {
            var rolId = filtro.RolId;
            consulta = consulta.Where(u => u.UsuarioRoles.Any(ur => ur.RoleId == rolId));
        }

        if (filtro.SedeId is int sedeId)
        {
            consulta = consulta.Where(u => u.UsuarioSedes.Any(us => us.SedeId == sedeId));
        }

        if (filtro.Activo is bool activo)
        {
            consulta = consulta.Where(u => u.Activo == activo);
        }

        var datos = await consulta
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.Email,
                u.Activo,
                u.DebeCambiarContrasena,
                u.LockoutEnd,
                Rol = u.UsuarioRoles.Select(ur => ur.Rol.Name).FirstOrDefault(),
                Sedes = u.UsuarioSedes.OrderBy(us => us.SedeId).Select(us => us.Sede.Nombre).ToList()
            })
            .ToListAsync();

        var ahora = DateTimeOffset.UtcNow;
        return datos
            .Select(d => new UsuarioListaItem(
                d.Id, d.NombreCompleto, d.Email ?? string.Empty, d.Rol ?? "Sin rol",
                string.Join(", ", d.Sedes), d.Activo, d.LockoutEnd > ahora, d.DebeCambiarContrasena))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<UsuarioDetalle?> ObtenerAsync(string id)
    {
        var d = await _db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                u.NombreCompleto,
                u.Email,
                u.Activo,
                u.DebeCambiarContrasena,
                u.LockoutEnd,
                u.FechaCreacion,
                RolId = u.UsuarioRoles.Select(ur => ur.RoleId).FirstOrDefault(),
                Rol = u.UsuarioRoles.Select(ur => ur.Rol.Name).FirstOrDefault(),
                SedeIds = u.UsuarioSedes.Select(us => us.SedeId).ToList(),
                Sedes = u.UsuarioSedes.OrderBy(us => us.SedeId).Select(us => us.Sede.Nombre).ToList()
            })
            .FirstOrDefaultAsync();

        if (d is null)
        {
            return null;
        }

        return new UsuarioDetalle(
            d.Id, d.NombreCompleto, d.Email ?? string.Empty, d.RolId, d.Rol ?? "Sin rol",
            d.SedeIds, string.Join(", ", d.Sedes), d.Activo, d.LockoutEnd > DateTimeOffset.UtcNow,
            d.DebeCambiarContrasena, d.FechaCreacion);
    }

    /// <inheritdoc />
    public async Task<Resultado> CrearAsync(DatosNuevoUsuario datos, string adminId)
    {
        var (rol, sedes, validacion) = await ValidarRolYSedesAsync(datos.RolId, datos.SedeIds);
        if (!validacion.Exito || rol is null)
        {
            return validacion;
        }

        var correo = datos.Correo.Trim();
        var usuario = new Usuario
        {
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            NombreCompleto = datos.NombreCompleto.Trim(),
            Activo = true,
            // La contraseña la define la Administradora: es temporal y se cambia en el primer ingreso.
            DebeCambiarContrasena = true,
            ContrasenaTemporalUsada = false,
            FechaCreacion = DateTime.Now
        };

        await using var transaccion = await _db.Database.BeginTransactionAsync();

        // Identity valida el correo único y la política de contraseña, y guarda solo el hash.
        var creado = await _usuarios.CreateAsync(usuario, datos.ContrasenaTemporal);
        if (!creado.Succeeded)
        {
            return Resultado.Error(creado.Errors.Select(e => e.Description).ToArray());
        }

        var conRol = await _usuarios.AddToRoleAsync(usuario, rol.Name!);
        if (!conRol.Succeeded)
        {
            return Resultado.Error(conRol.Errors.Select(e => e.Description).ToArray());
        }

        foreach (var sede in sedes)
        {
            _db.UsuarioSedes.Add(new UsuarioSede { UsuarioId = usuario.Id, SedeId = sede.Id, FechaAsignacion = DateTime.Now });
        }

        _bitacora.Agregar(TipoEventoSeguridad.CreacionUsuario, usuario.Id, adminId,
            valorNuevo: $"Rol: {rol.Name}; Sedes: {NombresSedes(sedes)}");

        await _db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarDatosAsync(string id, string nombreCompleto, string correo)
    {
        var usuario = await _usuarios.FindByIdAsync(id);
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        correo = correo.Trim();
        usuario.NombreCompleto = nombreCompleto.Trim();
        usuario.UserName = correo;
        usuario.Email = correo;
        usuario.EmailConfirmed = true;

        // UpdateAsync vuelve a validar que el correo no esté repetido.
        var resultado = await _usuarios.UpdateAsync(usuario);
        return resultado.Succeeded
            ? Resultado.Ok()
            : Resultado.Error(resultado.Errors.Select(e => e.Description).ToArray());
    }

    /// <inheritdoc />
    public async Task<Resultado> AsignarRolSedesAsync(string id, string rolId, IReadOnlyCollection<int> sedeIds, string adminId)
    {
        var usuario = await _db.Users
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .Include(u => u.UsuarioSedes).ThenInclude(us => us.Sede)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        var (rol, sedes, validacion) = await ValidarRolYSedesAsync(rolId, sedeIds);
        if (!validacion.Exito || rol is null)
        {
            return validacion;
        }

        var rolActual = usuario.UsuarioRoles.Select(ur => ur.Rol).FirstOrDefault();
        var cambiaRol = rolActual?.Id != rol.Id;

        if (cambiaRol && id == adminId)
        {
            return Resultado.Error("No puede cambiar su propio rol. Otra cuenta con el rol Administradora del sistema debe hacerlo.");
        }

        if (cambiaRol && rolActual?.EsDelSistema == true && !await ExisteOtraAdministradoraActivaAsync(id))
        {
            return Resultado.Error("Debe quedar al menos otra cuenta activa con el rol Administradora del sistema.");
        }

        var sedesAntes = usuario.UsuarioSedes.OrderBy(us => us.SedeId).ToList();
        var idsAntes = sedesAntes.Select(us => us.SedeId).ToList();
        var idsNuevos = sedes.Select(s => s.Id).OrderBy(x => x).ToList();
        var cambiaSedes = !idsAntes.SequenceEqual(idsNuevos);

        if (!cambiaRol && !cambiaSedes)
        {
            return Resultado.Ok();
        }

        await using var transaccion = await _db.Database.BeginTransactionAsync();

        if (cambiaRol)
        {
            // Exactamente un rol por usuario: se reemplaza el anterior.
            _db.UserRoles.RemoveRange(usuario.UsuarioRoles);
            _db.UserRoles.Add(new UsuarioRol { UserId = usuario.Id, RoleId = rol.Id, FechaAsignacion = DateTime.Now });
            _bitacora.Agregar(TipoEventoSeguridad.CambioRol, usuario.Id, adminId,
                valorAnterior: rolActual?.Name ?? "Sin rol", valorNuevo: rol.Name);
        }

        if (cambiaSedes)
        {
            var anteriores = NombresSedes(sedesAntes.Select(us => us.Sede));
            _db.UsuarioSedes.RemoveRange(sedesAntes.Where(us => !idsNuevos.Contains(us.SedeId)));
            foreach (var sede in sedes.Where(s => !idsAntes.Contains(s.Id)))
            {
                _db.UsuarioSedes.Add(new UsuarioSede { UsuarioId = usuario.Id, SedeId = sede.Id, FechaAsignacion = DateTime.Now });
            }

            _bitacora.Agregar(TipoEventoSeguridad.CambioSede, usuario.Id, adminId,
                valorAnterior: anteriores, valorNuevo: NombresSedes(sedes));
        }

        // Un security stamp nuevo obliga a renovar la sesión abierta del usuario (en máximo un minuto),
        // para que el nuevo rol y las nuevas sedes se apliquen de inmediato.
        RenovarSelloSeguridad(usuario);

        await _db.SaveChangesAsync();
        await transaccion.CommitAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarEstadoAsync(string id, bool activo, string adminId)
    {
        var usuario = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        if (usuario.Activo == activo)
        {
            return Resultado.Ok();
        }

        if (!activo)
        {
            if (id == adminId)
            {
                return Resultado.Error("No puede desactivar su propia cuenta.");
            }

            var esAdministradora = await _db.UserRoles.AnyAsync(ur => ur.UserId == id && ur.Rol.EsDelSistema);
            if (esAdministradora && !await ExisteOtraAdministradoraActivaAsync(id))
            {
                return Resultado.Error("Debe quedar al menos otra cuenta activa con el rol Administradora del sistema.");
            }
        }

        usuario.Activo = activo;
        _bitacora.Agregar(activo ? TipoEventoSeguridad.Activacion : TipoEventoSeguridad.Desactivacion,
            usuario.Id, adminId, valorAnterior: activo ? "Inactivo" : "Activo", valorNuevo: activo ? "Activo" : "Inactivo");

        // Al desactivar se renueva el security stamp: la sesión abierta del usuario se cierra.
        if (!activo)
        {
            RenovarSelloSeguridad(usuario);
        }

        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> RestablecerContrasenaAsync(string id, string contrasenaTemporal, string adminId)
    {
        var usuario = await _usuarios.FindByIdAsync(id);
        if (usuario is null)
        {
            return Resultado.Error("El usuario no existe.");
        }

        await using var transaccion = await _db.Database.BeginTransactionAsync();

        // Token interno de Identity: valida la política de contraseña, guarda el hash y cambia el
        // security stamp (cierra las sesiones abiertas del usuario).
        var token = await _usuarios.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _usuarios.ResetPasswordAsync(usuario, token, contrasenaTemporal);
        if (!resultado.Succeeded)
        {
            return Resultado.Error(resultado.Errors.Select(e => e.Description).ToArray());
        }

        // RF-009: sirve para un solo inicio de sesión y obliga a definir una nueva.
        usuario.DebeCambiarContrasena = true;
        usuario.ContrasenaTemporalUsada = false;

        // Se desbloquea la cuenta si estaba bloqueada por intentos fallidos.
        usuario.LockoutEnd = null;
        usuario.AccessFailedCount = 0;

        _bitacora.Agregar(TipoEventoSeguridad.RestablecimientoContrasena, usuario.Id, adminId,
            detalle: usuario.Activo
                ? "Se asignó una contraseña temporal."
                : "Se asignó una contraseña temporal; la cuenta está desactivada y no podrá ingresar hasta activarla.");

        var guardado = await _usuarios.UpdateAsync(usuario);
        if (!guardado.Succeeded)
        {
            return Resultado.Error(guardado.Errors.Select(e => e.Description).ToArray());
        }

        await transaccion.CommitAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<List<UsuarioPorRolItem>> UsuariosPorRolAsync(string rolId, int? sedeId)
    {
        var consulta = _db.UserRoles.AsNoTracking().Where(ur => ur.RoleId == rolId);

        if (sedeId is int sede)
        {
            consulta = consulta.Where(ur => ur.Usuario.UsuarioSedes.Any(us => us.SedeId == sede));
        }

        var datos = await consulta
            .OrderBy(ur => ur.Usuario.NombreCompleto)
            .Select(ur => new
            {
                ur.Usuario.NombreCompleto,
                ur.Usuario.Email,
                ur.Usuario.Activo,
                ur.FechaAsignacion,
                Sedes = ur.Usuario.UsuarioSedes.OrderBy(us => us.SedeId).Select(us => us.Sede.Nombre).ToList()
            })
            .ToListAsync();

        return datos
            .Select(d => new UsuarioPorRolItem(d.NombreCompleto, d.Email ?? string.Empty,
                string.Join(", ", d.Sedes), d.Activo, d.FechaAsignacion))
            .ToList();
    }

    /// <summary>Exactamente un rol y al menos una sede; una sola sede si el rol lo exige.</summary>
    private async Task<(Rol? Rol, List<Sede> Sedes, Resultado Validacion)> ValidarRolYSedesAsync(
        string rolId, IReadOnlyCollection<int> sedeIds)
    {
        var validacion = new Resultado();

        var rol = await _db.Roles.FirstOrDefaultAsync(r => r.Id == rolId);
        if (rol is null)
        {
            validacion.Errores.Add("Seleccione un rol válido.");
        }

        var ids = sedeIds.Distinct().ToList();
        var sedes = await _db.Sedes.Where(s => ids.Contains(s.Id) && s.Activa).OrderBy(s => s.Id).ToListAsync();

        if (ids.Count == 0)
        {
            validacion.Errores.Add("Asigne al menos una sede.");
        }
        else if (sedes.Count != ids.Count)
        {
            validacion.Errores.Add("Alguna de las sedes seleccionadas no es válida.");
        }

        if (rol?.SedeUnica == true && ids.Count != 1)
        {
            validacion.Errores.Add($"El rol «{rol.Name}» debe tener exactamente una sede.");
        }

        return (rol, sedes, validacion);
    }

    /// <summary>Cambia el sello de seguridad para que las sesiones abiertas del usuario se cierren en menos de 1 minuto.</summary>
    private static void RenovarSelloSeguridad(Usuario usuario)
    {
        usuario.SecurityStamp = Guid.NewGuid().ToString();
        usuario.ConcurrencyStamp = Guid.NewGuid().ToString();
    }

    /// <summary>¿Hay otra Administradora del sistema activa además del usuario indicado?</summary>
    private Task<bool> ExisteOtraAdministradoraActivaAsync(string exceptoUsuarioId) =>
        _db.Users.AnyAsync(u => u.Id != exceptoUsuarioId && u.Activo && u.UsuarioRoles.Any(ur => ur.Rol.EsDelSistema));

    /// <summary>Nombres de las sedes separados por coma, o «Ninguna».</summary>
    private static string NombresSedes(IEnumerable<Sede> sedes)
    {
        var nombres = sedes.Select(s => s.Nombre).ToList();
        return nombres.Count == 0 ? "Ninguna" : string.Join(", ", nombres);
    }
}
