using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Areas.Admin.Controllers;

/// <summary>Consulta de la bitácora de seguridad: cambios de rol, de sede, de estado y de contraseña.</summary>
[Area("Admin")]
[Permiso(Modulos.Administrador, AccionPermiso.Consultar)]
public class BitacoraController : Controller
{
    /// <summary>Máximo de eventos que se muestran en pantalla (los más recientes).</summary>
    private const int Maximo = 300;
    // Base de datos (la bitácora solo se consulta, no se modifica).
    private readonly AppDbContext _db;

    /// <summary>Recibe el contexto de base de datos.</summary>
    public BitacoraController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>GET: muestra la bitácora de seguridad con filtros por texto, tipo de evento y rango de fechas.</summary>
    [HttpGet]
    public async Task<IActionResult> Index(BitacoraViewModel filtro)
    {
        var consulta = _db.BitacoraSeguridad.AsNoTracking().AsQueryable();

        if (filtro.Tipo is TipoEventoSeguridad tipo)
        {
            consulta = consulta.Where(b => b.Tipo == tipo);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(b => b.UsuarioAfectado.NombreCompleto.Contains(texto)
                                           || b.UsuarioAfectado.Email!.Contains(texto));
        }

        if (filtro.Desde is DateTime desde)
        {
            var inicio = desde.Date;
            consulta = consulta.Where(b => b.Fecha >= inicio);
        }

        if (filtro.Hasta is DateTime hasta)
        {
            var fin = hasta.Date.AddDays(1);
            consulta = consulta.Where(b => b.Fecha < fin);
        }

        filtro.Maximo = Maximo;
        filtro.Registros = await consulta
            .OrderByDescending(b => b.Fecha)
            .Take(Maximo)
            .Select(b => new BitacoraItem
            {
                Fecha = b.Fecha,
                Tipo = b.Tipo,
                Afectado = b.UsuarioAfectado.NombreCompleto,
                AfectadoCorreo = b.UsuarioAfectado.Email,
                RealizadoPor = b.RealizadoPor != null ? b.RealizadoPor.NombreCompleto : "Sistema",
                ValorAnterior = b.ValorAnterior,
                ValorNuevo = b.ValorNuevo,
                Detalle = b.Detalle
            })
            .ToListAsync();

        return View(filtro);
    }
}
