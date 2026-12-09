using Ascojubo.Web.Authorization;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Admin;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Areas.Admin.Controllers;

/// <summary>Mantenimiento de roles y permisos por módulo y acción (RF-003, HU 8).</summary>
[Area("Admin")]
[Permiso(Modulos.Administrador, AccionPermiso.Consultar)]
public class RolesController : Controller
{
    // Servicio con las reglas de roles y permisos.
    private readonly IRolAdminService _roles;

    /// <summary>Recibe el servicio de roles.</summary>
    public RolesController(IRolAdminService roles)
    {
        _roles = roles;
    }

    /// <summary>GET: lista de roles con su alcance y cantidad de usuarios.</summary>
    [HttpGet]
    public async Task<IActionResult> Index() => View(await _roles.ListarAsync());

    /// <summary>GET: formulario de rol nuevo.</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear() => View("Formulario", await _roles.NuevoAsync());

    /// <summary>POST: crea el rol con sus permisos.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Crear)]
    public async Task<IActionResult> Crear(RolFormViewModel modelo)
    {
        modelo.Id = null;
        if (ModelState.IsValid)
        {
            var resultado = await _roles.CrearAsync(modelo);
            if (resultado.Exito)
            {
                TempData["Exito"] = $"Rol «{modelo.Nombre.Trim()}» creado.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in resultado.Errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        return View("Formulario", modelo);
    }

    /// <summary>GET: formulario de edición de un rol.</summary>
    [HttpGet]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(string id)
    {
        var modelo = await _roles.ObtenerAsync(id);
        return modelo is null ? NotFound() : View("Formulario", modelo);
    }

    /// <summary>POST: guarda los cambios del rol y sus permisos.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Editar)]
    public async Task<IActionResult> Editar(RolFormViewModel modelo)
    {
        if (ModelState.IsValid)
        {
            var resultado = await _roles.ActualizarAsync(modelo);
            if (resultado.Exito)
            {
                TempData["Exito"] = "Rol y permisos guardados. Los usuarios del rol ven el cambio en su siguiente acción.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in resultado.Errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }

        // Se recargan los datos que no viajan en el formulario (rol del sistema, cantidad de usuarios).
        var actual = string.IsNullOrEmpty(modelo.Id) ? null : await _roles.ObtenerAsync(modelo.Id);
        if (actual is null)
        {
            return NotFound();
        }

        modelo.EsDelSistema = actual.EsDelSistema;
        modelo.CantidadUsuarios = actual.CantidadUsuarios;
        modelo.Nombre = actual.Nombre;
        return View("Formulario", modelo);
    }

    /// <summary>POST: elimina un rol sin usuarios.</summary>
    [HttpPost]
    [Permiso(Modulos.Administrador, AccionPermiso.Eliminar)]
    public async Task<IActionResult> Eliminar(string id)
    {
        var resultado = await _roles.EliminarAsync(id);
        if (resultado.Exito)
        {
            TempData["Exito"] = "Rol eliminado.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", resultado.Errores);
        }

        return RedirectToAction(nameof(Index));
    }
}
