using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Admin;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Areas.Admin.Controllers;

/// <summary>
/// Módulo Administrador: usuarios, asignación de rol y sede, usuarios por rol y
/// restablecimiento de contraseña (RF-003, RF-009). Cada acción exige el permiso en el servidor.
/// </summary>
[Area("Admin")]
[Permiso(Modulos.Administrador, AccionPermiso.Consultar)]
public class UsuariosController : Controller
{
    // Base de datos, reglas de usuarios, administrador de usuarios y de sesiones de Identity.
    private readonly AppDbContext _db;
    private readonly IUsuarioAdminService _servicio;
    private readonly UserManager<Usuario> _usuarios;
    private readonly SignInManager<Usuario> _sesion;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public UsuariosController(
        AppDbContext db,
        IUsuarioAdminService servicio,
        UserManager<Usuario> usuarios,
        SignInManager<Usuario> sesion)
    {
        _db = db;
        _servicio = servicio;
        _usuarios = usuarios;
        _sesion = sesion;
    }

    /// <summary>Id de la Administradora que hace la acción (para la bitácora).</summary>
    private string AdminId => _usuarios.GetUserId(User)!;

    // ---------- Lista ----------

    /// <summary>GET: lista de usuarios con filtros por texto, rol y sede.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(FiltroUsuariosViewModel filtro)
    {
        bool? activo = filtro.Estado switch
        {
            "activos" => true,
            "inactivos" => false,
            _ => null
        };

        var modelo = new UsuariosIndexViewModel
        {
            Filtro = filtro,
            Usuarios = await _servicio.ListarAsync(new FiltroUsuarios(filtro.Buscar, filtro.RolId, filtro.SedeId, activo)),
            Roles = await OpcionesRolesAsync(),
            Sedes = await OpcionesSedesAsync()
        };

        return View(modelo);
    }

    // ---------- Crear ----------

    /// <summary>GET: formulario de usuario nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear()
    {
        var modelo = new UsuarioNuevoViewModel();
        await CargarOpcionesAsync(modelo);
        return View(modelo);
    }

    /// <summary>POST: crea el usuario con su rol, sedes y contraseña temporal.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(UsuarioNuevoViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _servicio.CrearAsync(
                new DatosNuevoUsuario(modelo.NombreCompleto, modelo.Correo, modelo.RolId, modelo.SedeIds, modelo.ContrasenaTemporal),
                AdminId);

            if (resultado.Exito)
            {
                TempData["Exito"] = $"Usuario {modelo.Correo.Trim()} creado. Comuníquele personalmente su contraseña temporal: " +
                                    "sirve para un solo ingreso y el sistema le pedirá definir una nueva.";
                return RedirectToAction(nameof(Index));
            }

            AgregarErrores(resultado);
        }

        await CargarOpcionesAsync(modelo);
        return View(modelo);
    }

    // ---------- Editar datos y estado ----------

    /// <summary>GET: formulario para editar nombre y correo.</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(string id)
    {
        var detalle = await _servicio.ObtenerAsync(id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(new UsuarioEditarViewModel
        {
            Id = detalle.Id,
            NombreCompleto = detalle.NombreCompleto,
            Correo = detalle.Correo,
            Detalle = detalle
        });
    }

    /// <summary>POST: guarda el nombre y el correo.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(UsuarioEditarViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _servicio.EditarDatosAsync(modelo.Id, modelo.NombreCompleto, modelo.Correo);
            if (resultado.Exito)
            {
                TempData["Exito"] = "Datos del usuario guardados.";
                return RedirectToAction(nameof(Editar), new { id = modelo.Id });
            }

            AgregarErrores(resultado);
        }

        modelo.Detalle = await _servicio.ObtenerAsync(modelo.Id);
        if (modelo.Detalle is null)
        {
            return NotFound();
        }

        return View(modelo);
    }

    /// <summary>POST: activa o desactiva la cuenta.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> CambiarEstado(string id, bool activo)
    {
        var resultado = await _servicio.CambiarEstadoAsync(id, activo, AdminId);
        if (resultado.Exito)
        {
            TempData["Exito"] = activo
                ? "Usuario activado: ya puede iniciar sesión."
                : "Usuario desactivado: no podrá iniciar sesión y su sesión abierta se cerrará en menos de un minuto.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", resultado.Errores);
        }

        return RedirectToAction(nameof(Editar), new { id });
    }

    // ---------- Asignar rol y sede ----------

    /// <summary>GET: formulario para cambiar el rol y las sedes de un usuario.</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> AsignarRolSede(string? id)
    {
        var modelo = new AsignarRolSedeViewModel { UsuarioId = id };

        if (!string.IsNullOrEmpty(id))
        {
            modelo.Detalle = await _servicio.ObtenerAsync(id);
            if (modelo.Detalle is null)
            {
                return NotFound();
            }

            modelo.RolId = modelo.Detalle.RolId ?? string.Empty;
            modelo.SedeIds = modelo.Detalle.SedeIds.ToList();
        }

        await CargarOpcionesAsync(modelo);
        return View(modelo);
    }

    /// <summary>POST: guarda el rol y las sedes.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> AsignarRolSede(AsignarRolSedeViewModel modelo)
    {
        if (string.IsNullOrEmpty(modelo.UsuarioId))
        {
            return RedirectToAction(nameof(AsignarRolSede));
        }

        if (ModelState.IsValid)
        {
            var resultado = await _servicio.AsignarRolSedesAsync(modelo.UsuarioId, modelo.RolId, modelo.SedeIds, AdminId);
            if (resultado.Exito)
            {
                // Si la Administradora cambió sus propias sedes, se renueva su sesión para que no se cierre.
                await RenovarSesionSiEsPropiaAsync(modelo.UsuarioId);
                TempData["Exito"] = "Rol y sedes guardados. El cambio quedó registrado en la bitácora.";
                return RedirectToAction(nameof(AsignarRolSede), new { id = modelo.UsuarioId });
            }

            AgregarErrores(resultado);
        }

        modelo.Detalle = await _servicio.ObtenerAsync(modelo.UsuarioId);
        await CargarOpcionesAsync(modelo);
        return View(modelo);
    }

    // ---------- Usuarios por rol ----------

    /// <summary>GET: consulta de usuarios por rol, con filtro por sede (HU 9).</summary>
    [HttpGet]
    public async Task<IActionResult> PorRol(string? rolId, int? sedeId)
    {
        var modelo = new UsuariosPorRolViewModel
        {
            RolId = rolId,
            SedeId = sedeId,
            Roles = await OpcionesRolesAsync(),
            Sedes = await OpcionesSedesAsync()
        };

        if (!string.IsNullOrEmpty(rolId))
        {
            modelo.NombreRol = await _db.Roles.Where(r => r.Id == rolId).Select(r => r.Name).FirstOrDefaultAsync();
            if (modelo.NombreRol is not null)
            {
                modelo.Usuarios = await _servicio.UsuariosPorRolAsync(rolId, sedeId);
            }
        }

        return View(modelo);
    }

    // ---------- Restablecer contraseña (RF-009) ----------

    /// <summary>GET: formulario para asignar una contraseña temporal (RF-009).</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Restablecer(string? id)
    {
        var modelo = new RestablecerViewModel { UsuarioId = id ?? string.Empty };

        if (!string.IsNullOrEmpty(id))
        {
            modelo.Detalle = await _servicio.ObtenerAsync(id);
            if (modelo.Detalle is null)
            {
                return NotFound();
            }
        }

        modelo.Usuarios = await OpcionesUsuariosAsync();
        return View(modelo);
    }

    /// <summary>POST: asigna la contraseña temporal y obliga a cambiarla.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Restablecer(RestablecerViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _servicio.RestablecerContrasenaAsync(modelo.UsuarioId, modelo.ContrasenaTemporal, AdminId);
            if (resultado.Exito)
            {
                await RenovarSesionSiEsPropiaAsync(modelo.UsuarioId);
                TempData["Exito"] = "Contraseña temporal asignada. Comuníquesela personalmente al usuario: sirve para un solo " +
                                    "ingreso y el sistema le pedirá definir una nueva.";
                return RedirectToAction(nameof(Restablecer), new { id = modelo.UsuarioId });
            }

            AgregarErrores(resultado);
        }

        if (!string.IsNullOrEmpty(modelo.UsuarioId))
        {
            modelo.Detalle = await _servicio.ObtenerAsync(modelo.UsuarioId);
        }

        modelo.Usuarios = await OpcionesUsuariosAsync();
        return View(modelo);
    }

    // ---------- Apoyo ----------

    /// <summary>Pasa los errores del servicio al formulario para mostrarlos.</summary>
    private void AgregarErrores(Resultado resultado)
    {
        foreach (var error in resultado.Errores)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    /// <summary>Si la Administradora se cambió a sí misma, renueva su sesión para que el menú refleje el cambio.</summary>
    private async Task RenovarSesionSiEsPropiaAsync(string usuarioId)
    {
        if (usuarioId != AdminId)
        {
            return;
        }

        var yo = await _usuarios.FindByIdAsync(usuarioId);
        if (yo is not null)
        {
            await _sesion.RefreshSignInAsync(yo);
        }
    }

    /// <summary>Llena las listas de roles y sedes del formulario de usuario nuevo.</summary>
    private async Task CargarOpcionesAsync(UsuarioNuevoViewModel modelo)
    {
        modelo.Roles = await OpcionesRolesAsync();
        modelo.SedesDisponibles = await SedesDisponiblesAsync();
        modelo.RolesSedeUnica = await RolesSedeUnicaAsync();
    }

    /// <summary>Llena las listas de usuarios, roles y sedes del formulario de rol y sede.</summary>
    private async Task CargarOpcionesAsync(AsignarRolSedeViewModel modelo)
    {
        modelo.Usuarios = await OpcionesUsuariosAsync();
        modelo.Roles = await OpcionesRolesAsync();
        modelo.SedesDisponibles = await SedesDisponiblesAsync();
        modelo.RolesSedeUnica = await RolesSedeUnicaAsync();
    }

    /// <summary>Roles para listas desplegables.</summary>
    private async Task<List<SelectListItem>> OpcionesRolesAsync()
    {
        var roles = await _db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => new { r.Id, r.Name }).ToListAsync();
        return roles.Select(r => new SelectListItem(r.Name, r.Id)).ToList();
    }

    /// <summary>Sedes para listas desplegables.</summary>
    private async Task<List<SelectListItem>> OpcionesSedesAsync()
    {
        var sedes = await SedesDisponiblesAsync();
        return sedes.Select(s => new SelectListItem(s.Nombre, s.Id.ToString())).ToList();
    }

    /// <summary>Sedes activas para las casillas de selección.</summary>
    private async Task<List<OpcionSede>> SedesDisponiblesAsync() =>
        await _db.Sedes.AsNoTracking()
            .Where(s => s.Activa)
            .OrderBy(s => s.Id)
            .Select(s => new OpcionSede { Id = s.Id, Nombre = s.Nombre })
            .ToListAsync();

    /// <summary>Nombres de los roles que exigen exactamente una sede (lo usa el script de la vista).</summary>
    private async Task<List<string>> RolesSedeUnicaAsync() =>
        await _db.Roles.AsNoTracking().Where(r => r.SedeUnica == true).Select(r => r.Name!).ToListAsync();

    /// <summary>Usuarios para la lista desplegable.</summary>
    private async Task<List<SelectListItem>> OpcionesUsuariosAsync()
    {
        var usuarios = await _db.Users.AsNoTracking()
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new { u.Id, u.NombreCompleto, u.Email, u.Activo })
            .ToListAsync();

        return usuarios
            .Select(u => new SelectListItem($"{u.NombreCompleto} ({u.Email}){(u.Activo ? "" : " - inactivo")}", u.Id))
            .ToList();
    }
}
