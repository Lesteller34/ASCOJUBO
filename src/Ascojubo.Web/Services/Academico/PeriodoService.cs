using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Fila de la lista de períodos, con la cantidad de grupos que usan cada uno.</summary>
public sealed record PeriodoListaItem(int Id, string Nombre, DateOnly FechaInicio, DateOnly FechaFin, bool Activo, int CantidadGrupos);

/// <summary>Datos del formulario de período.</summary>
public sealed record DatosPeriodo(string Nombre, DateOnly FechaInicio, DateOnly FechaFin);

/// <summary>Gestión de períodos lectivos (comunes a todas las sedes).</summary>
public interface IPeriodoService
{
    /// <summary>Todos los períodos, el más reciente primero.</summary>
    Task<List<PeriodoListaItem>> ListarAsync();
    /// <summary>Un período por su Id, o null si no existe.</summary>
    Task<Periodo?> ObtenerAsync(int id);
    /// <summary>Crea un período (solo roles con alcance «Todas las sedes»).</summary>
    Task<Resultado> CrearAsync(DatosPeriodo datos);
    /// <summary>Modifica nombre y fechas de un período.</summary>
    Task<Resultado> EditarAsync(int id, DatosPeriodo datos);
    /// <summary>Activa o desactiva un período.</summary>
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);

    /// <summary>Períodos activos para elegir al abrir un grupo (el más reciente primero).</summary>
    Task<List<Periodo>> ActivosAsync();
}

/// <summary>
/// Períodos lectivos. Igual que el catálogo de cursos, son comunes a todas las sedes:
/// solo los modifica un rol con alcance «Todas las sedes».
/// </summary>
public class PeriodoService : IPeriodoService
{
    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public PeriodoService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <inheritdoc />
    public async Task<List<PeriodoListaItem>> ListarAsync() =>
        await _db.Periodos.AsNoTracking()
            .OrderByDescending(p => p.FechaInicio)
            .Select(p => new PeriodoListaItem(p.Id, p.Nombre, p.FechaInicio, p.FechaFin, p.Activo,
                _db.Grupos.Count(g => g.PeriodoId == p.Id)))
            .ToListAsync();

    /// <inheritdoc />
    public Task<Periodo?> ObtenerAsync(int id) => _db.Periodos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    /// <inheritdoc />
    public async Task<List<Periodo>> ActivosAsync() =>
        await _db.Periodos.AsNoTracking().Where(p => p.Activo).OrderByDescending(p => p.FechaInicio).ToListAsync();

    /// <inheritdoc />
    public async Task<Resultado> CrearAsync(DatosPeriodo datos)
    {
        // 1. Solo roles con alcance global modifican los períodos.
        if (!(await _acceso.ObtenerAsync()).EscrituraGlobal)
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar los períodos.");
        }

        // 2. Validar nombre único y fechas coherentes.
        var validacion = await ValidarAsync(datos, idActual: null);
        if (!validacion.Exito)
        {
            return validacion;
        }

        // 3. Guardar.
        _db.Periodos.Add(new Periodo
        {
            Nombre = datos.Nombre.Trim(),
            FechaInicio = datos.FechaInicio,
            FechaFin = datos.FechaFin,
            Activo = true
        });
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarAsync(int id, DatosPeriodo datos)
    {
        if (!(await _acceso.ObtenerAsync()).EscrituraGlobal)
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar los períodos.");
        }

        var periodo = await _db.Periodos.FirstOrDefaultAsync(p => p.Id == id);
        if (periodo is null)
        {
            return Resultado.Error("El período no existe.");
        }

        var validacion = await ValidarAsync(datos, idActual: id);
        if (!validacion.Exito)
        {
            return validacion;
        }

        periodo.Nombre = datos.Nombre.Trim();
        periodo.FechaInicio = datos.FechaInicio;
        periodo.FechaFin = datos.FechaFin;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        if (!(await _acceso.ObtenerAsync()).EscrituraGlobal)
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar los períodos.");
        }

        var periodo = await _db.Periodos.FirstOrDefaultAsync(p => p.Id == id);
        if (periodo is null)
        {
            return Resultado.Error("El período no existe.");
        }

        // Un período inactivo ya no aparece para abrir grupos nuevos; sus grupos se conservan.
        periodo.Activo = activo;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <summary>Valida nombre obligatorio y único, y que la fecha de fin sea posterior a la de inicio.</summary>
    private async Task<Resultado> ValidarAsync(DatosPeriodo datos, int? idActual)
    {
        var resultado = new Resultado();
        var nombre = datos.Nombre?.Trim() ?? string.Empty;

        if (nombre.Length == 0)
        {
            resultado.Errores.Add("Ingrese el nombre del período.");
        }
        else if (await _db.Periodos.AnyAsync(p => p.Nombre == nombre && p.Id != (idActual ?? 0)))
        {
            resultado.Errores.Add($"Ya existe un período llamado «{nombre}».");
        }

        if (datos.FechaFin <= datos.FechaInicio)
        {
            resultado.Errores.Add("La fecha de fin debe ser posterior a la fecha de inicio.");
        }

        return resultado;
    }
}
