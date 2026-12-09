using System.Diagnostics;
using System.Security.Claims;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models;
using Ascojubo.Web.Services;
using Ascojubo.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Controllers;

/// <summary>Panel principal: muestra solo los módulos que el rol del usuario puede consultar.</summary>
public class PanelController : Controller
{
    // Base de datos, permisos y alcance por sede del usuario.
    private readonly AppDbContext _db;
    private readonly IPermisoService _permisos;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public PanelController(AppDbContext db, IPermisoService permisos, IAccesoSedeService acceso)
    {
        _db = db;
        _permisos = permisos;
        _acceso = acceso;
    }

    /// <summary>GET: panel principal con el nombre, rol y sedes del usuario y los módulos que puede usar.</summary>
    public async Task<IActionResult> Index()
    {
        var alcance = await _acceso.ObtenerAsync();
        var idsSedes = alcance.SedesAsignadas.ToList();

        var sedes = await _db.Sedes
            .Where(s => idsSedes.Contains(s.Id))
            .OrderBy(s => s.Id)
            .Select(s => s.Nombre)
            .ToListAsync();

        var modelo = new PanelViewModel
        {
            NombreCompleto = User.FindFirstValue(ClaimsAscojubo.NombreCompleto) ?? User.Identity?.Name ?? string.Empty,
            Rol = User.FindFirstValue(ClaimTypes.Role) ?? "Sin rol asignado",
            Sedes = sedes,
            Modulos = await _permisos.ModulosVisiblesAsync()
        };

        return View(modelo);
    }

    /// <summary>Pantalla de error genérica (se usa fuera del entorno de desarrollo).</summary>
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
