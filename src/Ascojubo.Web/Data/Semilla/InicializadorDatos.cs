using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Data.Semilla;

/// <summary>
/// Carga los datos iniciales al arrancar la aplicación: 3 sedes, 6 módulos, 4 roles con sus
/// permisos y la cuenta inicial de la Administradora del sistema.
/// Es idempotente: solo crea lo que falta y no sobrescribe cambios hechos desde el sistema
/// (excepto los permisos del rol protegido, que siempre se dejan completos).
/// </summary>
public class InicializadorDatos
{
    // Dependencias: base de datos, administradores de usuarios y roles de Identity, bitácora, configuración y registro de mensajes.
    private readonly AppDbContext _db;
    private readonly UserManager<Usuario> _usuarios;
    private readonly RoleManager<Rol> _roles;
    private readonly IBitacoraService _bitacora;
    private readonly IConfiguration _config;
    private readonly ILogger<InicializadorDatos> _log;

    /// <summary>Recibe las dependencias por inyección (se crea una vez al arrancar, en Program.cs).</summary>
    public InicializadorDatos(
        AppDbContext db,
        UserManager<Usuario> usuarios,
        RoleManager<Rol> roles,
        IBitacoraService bitacora,
        IConfiguration config,
        ILogger<InicializadorDatos> log)
    {
        _db = db;
        _usuarios = usuarios;
        _roles = roles;
        _bitacora = bitacora;
        _config = config;
        _log = log;
    }

    /// <summary>Punto de entrada: carga los datos solo si la base ya tiene todas las migraciones aplicadas.</summary>
    public async Task EjecutarAsync()
    {
        if (!_db.Database.GetMigrations().Any())
        {
            _log.LogWarning("No hay migraciones en el proyecto. Ejecute 'dotnet ef migrations add Inicial'. No se cargaron datos semilla.");
            return;
        }

        var pendientes = (await _db.Database.GetPendingMigrationsAsync()).ToList();
        if (pendientes.Count > 0)
        {
            _log.LogWarning("Hay {Cantidad} migración(es) pendiente(s). Ejecute 'dotnet ef database update'. No se cargaron datos semilla.",
                pendientes.Count);
            return;
        }

        await SembrarSedesAsync();
        await SembrarModulosAsync();
        await SembrarRolesAsync();
        await SembrarAdministradoraAsync();
    }

    /// <summary>Crea las 3 sedes (Sede Principal, Sede 2 y Sede 3) si la tabla está vacía.</summary>
    private async Task SembrarSedesAsync()
    {
        if (await _db.Sedes.AnyAsync())
        {
            return;
        }

        _db.Sedes.AddRange(
            new Sede { Nombre = "Sede Principal", Ubicacion = "Guácimo Centro" },
            new Sede { Nombre = "Sede 2" },
            new Sede { Nombre = "Sede 3" });

        await _db.SaveChangesAsync();
        _log.LogInformation("Sedes iniciales creadas.");
    }

    /// <summary>Crea los módulos del catálogo que todavía no existan.</summary>
    private async Task SembrarModulosAsync()
    {
        var existentes = await _db.Modulos.Select(m => m.Clave).ToListAsync();
        foreach (var (clave, nombre, orden) in Modulos.Catalogo)
        {
            if (!existentes.Contains(clave))
            {
                _db.Modulos.Add(new Modulo { Clave = clave, Nombre = nombre, Orden = orden });
            }
        }

        await _db.SaveChangesAsync();
    }

    /// <summary>Permisos por módulo: (Consultar, Crear, Editar, Eliminar).</summary>
    private sealed record DefinicionRol(
        string Nombre,
        string Descripcion,
        AlcanceSede Lectura,
        AlcanceSede Escritura,
        bool EsDelSistema,
        bool SedeUnica,
        Dictionary<string, (bool C, bool Cr, bool E, bool El)> Permisos);

    /// <summary>Matriz inicial de roles: alcance por sede y permisos por módulo (según el prototipo aprobado).</summary>
    private static IEnumerable<DefinicionRol> DefinicionesRoles()
    {
        var todo = (true, true, true, true);

        yield return new DefinicionRol(
            RolesSistema.Administradora,
            "Encargada del Programa. Acceso total, incluido el módulo Administrador.",
            AlcanceSede.Todas, AlcanceSede.Todas, EsDelSistema: true, SedeUnica: false,
            Modulos.Catalogo.ToDictionary(m => m.Clave, _ => todo));

        yield return new DefinicionRol(
            RolesSistema.Asistente,
            "Ve y modifica la información de todas las sedes.",
            AlcanceSede.Todas, AlcanceSede.Todas, EsDelSistema: false, SedeUnica: false,
            new()
            {
                [Modulos.Estudiantes] = todo,
                [Modulos.Profesores] = todo,
                [Modulos.CursosGrupos] = todo,
                // Un certificado emitido no se edita ni se elimina.
                [Modulos.Certificaciones] = (true, true, false, false),
                [Modulos.Reportes] = (true, false, false, false)
            });

        // Según el prototipo «Mantenimiento de roles y permisos».
        // Decisión aprobada: consulta todas las sedes y modifica solo la suya.
        yield return new DefinicionRol(
            RolesSistema.AdministradorSede,
            "Consulta las tres sedes y modifica solo la información de su sede.",
            AlcanceSede.Todas, AlcanceSede.SedesAsignadas, EsDelSistema: false, SedeUnica: true,
            new()
            {
                [Modulos.Estudiantes] = (true, true, true, false),
                [Modulos.Profesores] = (true, false, false, false),
                [Modulos.CursosGrupos] = (true, true, true, false),
                [Modulos.Certificaciones] = (true, true, false, false),
                [Modulos.Reportes] = (true, false, false, false)
            });

        yield return new DefinicionRol(
            RolesSistema.Docente,
            "Solo consulta los grupos que tiene asignados y sus estudiantes.",
            AlcanceSede.GruposPropios, AlcanceSede.Ninguna, EsDelSistema: false, SedeUnica: false,
            new()
            {
                [Modulos.CursosGrupos] = (true, false, false, false)
            });
    }

    /// <summary>Crea los roles en una base vacía, completa SedeUnica cuando falta y deja completos los permisos del rol del sistema.</summary>
    private async Task SembrarRolesAsync()
    {
        var modulos = await _db.Modulos.ToDictionaryAsync(m => m.Clave);

        // Los roles iniciales se crean solo en una base vacía. Si después la Administradora
        // elimina uno de ellos a propósito, no se vuelve a crear al reiniciar.
        var hayRoles = await _db.Roles.AnyAsync();

        foreach (var def in DefinicionesRoles())
        {
            var rol = await _roles.FindByNameAsync(def.Nombre);
            var esNuevo = rol is null;

            if (rol is null && hayRoles && !def.EsDelSistema)
            {
                continue;
            }

            if (rol is null)
            {
                rol = new Rol(def.Nombre)
                {
                    Descripcion = def.Descripcion,
                    AlcanceLectura = def.Lectura,
                    AlcanceEscritura = def.Escritura,
                    EsDelSistema = def.EsDelSistema,
                    SedeUnica = def.SedeUnica
                };

                var resultado = await _roles.CreateAsync(rol);
                if (!resultado.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"No se pudo crear el rol {def.Nombre}: {string.Join("; ", resultado.Errors.Select(e => e.Description))}");
                }
            }

            // Bases creadas antes del módulo Administrador: se completa la regla de sede única una sola vez.
            if (rol.SedeUnica is null)
            {
                rol.SedeUnica = def.SedeUnica;
                await _roles.UpdateAsync(rol);
            }

            // Los roles nuevos reciben su matriz inicial. El rol protegido siempre conserva
            // todos los permisos, incluso sobre módulos que se agreguen en el futuro.
            if (!esNuevo && !def.EsDelSistema)
            {
                continue;
            }

            foreach (var (clave, (c, cr, e, el)) in def.Permisos)
            {
                var modulo = modulos[clave];
                var permiso = await _db.PermisosRol.FindAsync(rol.Id, modulo.Id);
                if (permiso is null)
                {
                    permiso = new PermisoRol { RolId = rol.Id, ModuloId = modulo.Id };
                    _db.PermisosRol.Add(permiso);
                }

                permiso.Consultar = c;
                permiso.Crear = cr;
                permiso.Editar = e;
                permiso.Eliminar = el;
            }

            await _db.SaveChangesAsync();
        }
    }

    /// <summary>Crea la cuenta de la Administradora con la contraseña temporal de user-secrets y cambio obligatorio.</summary>
    private async Task SembrarAdministradoraAsync()
    {
        var existentes = await _usuarios.GetUsersInRoleAsync(RolesSistema.Administradora);
        if (existentes.Count > 0)
        {
            return;
        }

        var correo = _config["Semilla:Administradora:Correo"];
        var nombre = _config["Semilla:Administradora:NombreCompleto"] ?? "Encargada del Programa";
        var contrasena = _config["Semilla:Administradora:ContrasenaInicial"];

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            throw new InvalidOperationException(
                "Falta configurar la cuenta inicial de la Administradora. Ejecute en la carpeta del proyecto web: " +
                "dotnet user-secrets set \"Semilla:Administradora:ContrasenaInicial\" \"<contraseña temporal>\" " +
                "(y revise Semilla:Administradora:Correo en appsettings.json).");
        }

        var admin = new Usuario
        {
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            NombreCompleto = nombre,
            Activo = true,
            // Es una contraseña temporal: se exige cambiarla en el primer ingreso.
            DebeCambiarContrasena = true,
            ContrasenaTemporalUsada = false,
            FechaCreacion = DateTime.Now
        };

        var creado = await _usuarios.CreateAsync(admin, contrasena);
        if (!creado.Succeeded)
        {
            throw new InvalidOperationException(
                "No se pudo crear la cuenta de la Administradora: " +
                string.Join("; ", creado.Errors.Select(e => e.Description)));
        }

        await _usuarios.AddToRoleAsync(admin, RolesSistema.Administradora);

        var sedes = await _db.Sedes.Select(s => s.Id).ToListAsync();
        foreach (var sedeId in sedes)
        {
            _db.UsuarioSedes.Add(new UsuarioSede { UsuarioId = admin.Id, SedeId = sedeId });
        }

        _bitacora.Agregar(TipoEventoSeguridad.CreacionUsuario, admin.Id, realizadoPorId: null,
            valorNuevo: RolesSistema.Administradora, detalle: "Cuenta inicial creada por los datos semilla.");

        await _db.SaveChangesAsync();
        _log.LogInformation("Cuenta inicial de la Administradora creada: {Correo}", correo);
    }
}
