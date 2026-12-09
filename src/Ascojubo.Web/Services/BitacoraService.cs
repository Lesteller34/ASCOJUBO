using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Services;

/// <summary>Registro de eventos de seguridad: cambios de rol, sede, contraseña y estado de usuarios.</summary>
public interface IBitacoraService
{
    /// <summary>Agrega el evento al contexto sin guardar, para que se guarde junto con el cambio que lo origina.</summary>
    void Agregar(TipoEventoSeguridad tipo, string usuarioAfectadoId, string? realizadoPorId,
        string? valorAnterior = null, string? valorNuevo = null, string? detalle = null);

    /// <summary>Agrega el evento y guarda de inmediato.</summary>
    Task RegistrarAsync(TipoEventoSeguridad tipo, string usuarioAfectadoId, string? realizadoPorId,
        string? valorAnterior = null, string? valorNuevo = null, string? detalle = null);
}

/// <summary>Implementación que guarda los eventos en la tabla BitacoraSeguridad.</summary>
public class BitacoraService : IBitacoraService
{
    // Contexto de base de datos compartido con el servicio que origina el evento.
    private readonly AppDbContext _db;

    /// <summary>Recibe el contexto de la solicitud actual (el mismo que usa el servicio que llama).</summary>
    public BitacoraService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public void Agregar(TipoEventoSeguridad tipo, string usuarioAfectadoId, string? realizadoPorId,
        string? valorAnterior = null, string? valorNuevo = null, string? detalle = null)
    {
        _db.BitacoraSeguridad.Add(new BitacoraSeguridad
        {
            Fecha = DateTime.Now,
            Tipo = tipo,
            UsuarioAfectadoId = usuarioAfectadoId,
            RealizadoPorId = realizadoPorId,
            ValorAnterior = valorAnterior,
            ValorNuevo = valorNuevo,
            Detalle = detalle
        });
    }

    /// <inheritdoc />
    public async Task RegistrarAsync(TipoEventoSeguridad tipo, string usuarioAfectadoId, string? realizadoPorId,
        string? valorAnterior = null, string? valorNuevo = null, string? detalle = null)
    {
        Agregar(tipo, usuarioAfectadoId, realizadoPorId, valorAnterior, valorNuevo, detalle);
        await _db.SaveChangesAsync();
    }
}
