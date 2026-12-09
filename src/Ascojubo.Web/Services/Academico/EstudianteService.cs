using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Filtros de la lista de estudiantes: texto (nombre o cédula), sede, estado y página.</summary>
public sealed record FiltroEstudiantes(string? Buscar, int? SedeId, bool? Activo, int Pagina);

/// <summary>Fila de la lista de estudiantes; PuedeModificar indica si su sede está en el alcance de escritura.</summary>
public sealed record EstudianteListaItem(
    int Id, string Cedula, string NombreCompleto, string Sede, bool Activo, bool PuedeModificar);

/// <summary>Ficha completa de un estudiante, con quién lo registró y los datos de baja.</summary>
public sealed record EstudianteDetalle(
    int Id, string Cedula, string NombreCompleto, string? Correo, string? Telefono,
    int SedeId, string Sede, bool ConsentimientoDatos, DateTime? FechaConsentimiento,
    bool Activo, DateTime FechaRegistro, string? RegistradoPor,
    DateTime? FechaBaja, string? MotivoBaja, string? BajaPor, bool PuedeModificar);

/// <summary>Datos que se capturan en el formulario de registro o edición.</summary>
public sealed record DatosEstudiante(
    string Cedula, string NombreCompleto, string? Correo, string? Telefono, int SedeId, bool ConsentimientoDatos);

/// <summary>Registro, consulta, edición y baja de estudiantes (RF-001), con filtro por sede en el servidor.</summary>
public interface IEstudianteService
{
    /// <summary>Lista paginada de los estudiantes visibles para el usuario, con los filtros aplicados.</summary>
    Task<Pagina<EstudianteListaItem>> ListarAsync(FiltroEstudiantes filtro);
    /// <summary>Ficha de un estudiante, o null si no existe o está fuera del alcance de lectura.</summary>
    Task<EstudianteDetalle?> ObtenerAsync(int id);
    /// <summary>Registra un estudiante nuevo; devuelve el resultado y el Id creado.</summary>
    Task<(Resultado Resultado, int? Id)> CrearAsync(DatosEstudiante datos, string usuarioId);
    /// <summary>Modifica los datos de un estudiante de una sede que el usuario puede modificar.</summary>
    Task<Resultado> EditarAsync(int id, DatosEstudiante datos);
    /// <summary>Da de baja al estudiante con un motivo y retira sus matrículas activas.</summary>
    Task<Resultado> DarDeBajaAsync(int id, string motivo, string usuarioId);
    /// <summary>Vuelve a activar a un estudiante dado de baja.</summary>
    Task<Resultado> ReactivarAsync(int id);
    /// <summary>Sedes que el usuario puede consultar (para el filtro de la lista).</summary>
    Task<List<OpcionSede>> SedesConsultablesAsync();
    /// <summary>Sedes que el usuario puede modificar (para el formulario).</summary>
    Task<List<OpcionSede>> SedesModificablesAsync();
}

/// <summary>
/// RF-001. El filtro por sede se aplica aquí, en el servidor: toda consulta pasa por
/// <see cref="VisiblesAsync"/> y toda modificación valida la sede contra el alcance del usuario.
/// </summary>
public class EstudianteService : IEstudianteService
{
    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public EstudianteService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <summary>Estudiantes que el usuario actual puede consultar según el alcance de su rol.</summary>
    private async Task<IQueryable<Estudiante>> VisiblesAsync()
    {
        var alcance = await _acceso.ObtenerAsync();
        var consulta = _db.Estudiantes.AsQueryable();
        var sedes = alcance.SedesLectura;

        // null = todas las sedes. El rol Docente (solo sus grupos) no tiene acceso a este módulo.
        return sedes is null ? consulta : consulta.Where(e => sedes.Contains(e.SedeId));
    }

    /// <inheritdoc />
    public async Task<Pagina<EstudianteListaItem>> ListarAsync(FiltroEstudiantes filtro)
    {
        var alcance = await _acceso.ObtenerAsync();
        var consulta = (await VisiblesAsync()).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            var cedula = Cedulas.Normalizar(texto);
            consulta = cedula.Length > 0
                ? consulta.Where(e => e.NombreCompleto.Contains(texto) || e.Cedula.Contains(cedula))
                : consulta.Where(e => e.NombreCompleto.Contains(texto));
        }

        if (filtro.SedeId is int sedeId)
        {
            consulta = consulta.Where(e => e.SedeId == sedeId);
        }

        if (filtro.Activo is bool activo)
        {
            consulta = consulta.Where(e => e.Activo == activo);
        }

        var pagina = Paginacion.Normalizar(filtro.Pagina);
        var total = await consulta.CountAsync();
        var datos = await consulta
            .OrderBy(e => e.NombreCompleto)
            .Skip((pagina - 1) * Paginacion.TamanoPagina)
            .Take(Paginacion.TamanoPagina)
            .Select(e => new { e.Id, e.Cedula, e.NombreCompleto, Sede = e.Sede.Nombre, e.SedeId, e.Activo })
            .ToListAsync();

        var items = datos
            .Select(e => new EstudianteListaItem(e.Id, e.Cedula, e.NombreCompleto, e.Sede, e.Activo,
                alcance.PuedeModificarSede(e.SedeId)))
            .ToList();

        return new Pagina<EstudianteListaItem>(items, total, pagina, Paginacion.TamanoPagina);
    }

    /// <inheritdoc />
    public async Task<EstudianteDetalle?> ObtenerAsync(int id)
    {
        var alcance = await _acceso.ObtenerAsync();
        var e = await (await VisiblesAsync()).AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Cedula, x.NombreCompleto, x.Correo, x.Telefono, x.SedeId, Sede = x.Sede.Nombre,
                x.ConsentimientoDatos, x.FechaConsentimiento, x.Activo, x.FechaRegistro,
                RegistradoPor = x.RegistradoPor != null ? x.RegistradoPor.NombreCompleto : null,
                x.FechaBaja, x.MotivoBaja,
                BajaPor = x.BajaPor != null ? x.BajaPor.NombreCompleto : null
            })
            .FirstOrDefaultAsync();

        return e is null
            ? null
            : new EstudianteDetalle(e.Id, e.Cedula, e.NombreCompleto, e.Correo, e.Telefono, e.SedeId, e.Sede,
                e.ConsentimientoDatos, e.FechaConsentimiento, e.Activo, e.FechaRegistro, e.RegistradoPor,
                e.FechaBaja, e.MotivoBaja, e.BajaPor, alcance.PuedeModificarSede(e.SedeId));
    }

    /// <inheritdoc />
    public async Task<(Resultado Resultado, int? Id)> CrearAsync(DatosEstudiante datos, string usuarioId)
    {
        var cedula = Cedulas.Normalizar(datos.Cedula);
        var validacion = await ValidarAsync(datos, cedula, idActual: null);
        if (!validacion.Exito)
        {
            return (validacion, null);
        }

        var estudiante = new Estudiante
        {
            Cedula = cedula,
            NombreCompleto = datos.NombreCompleto.Trim(),
            Correo = Limpiar(datos.Correo),
            Telefono = Limpiar(datos.Telefono),
            SedeId = datos.SedeId,
            ConsentimientoDatos = true,
            FechaConsentimiento = DateTime.Now,
            Activo = true,
            FechaRegistro = DateTime.Now,
            RegistradoPorId = usuarioId
        };

        _db.Estudiantes.Add(estudiante);
        if (!await GuardarAsync(cedula, idActual: null))
        {
            return (Resultado.Error(MensajeCedulaRepetida(cedula)), null);
        }

        return (Resultado.Ok(), estudiante.Id);
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarAsync(int id, DatosEstudiante datos)
    {
        var estudiante = await (await VisiblesAsync()).FirstOrDefaultAsync(e => e.Id == id);
        if (estudiante is null)
        {
            return Resultado.Error("El estudiante no existe.");
        }

        var alcance = await _acceso.ObtenerAsync();
        if (!alcance.PuedeModificarSede(estudiante.SedeId))
        {
            return Resultado.Error("No tiene permiso para modificar estudiantes de esa sede.");
        }

        if (!estudiante.Activo)
        {
            return Resultado.Error("El estudiante está dado de baja. Reactívelo antes de editarlo.");
        }

        var cedula = Cedulas.Normalizar(datos.Cedula);
        var validacion = await ValidarAsync(datos, cedula, idActual: id);
        if (!validacion.Exito)
        {
            return validacion;
        }

        estudiante.Cedula = cedula;
        estudiante.NombreCompleto = datos.NombreCompleto.Trim();
        estudiante.Correo = Limpiar(datos.Correo);
        estudiante.Telefono = Limpiar(datos.Telefono);
        estudiante.SedeId = datos.SedeId;
        if (!estudiante.ConsentimientoDatos)
        {
            estudiante.ConsentimientoDatos = true;
            estudiante.FechaConsentimiento = DateTime.Now;
        }

        return await GuardarAsync(cedula, id) ? Resultado.Ok() : Resultado.Error(MensajeCedulaRepetida(cedula));
    }

    /// <inheritdoc />
    public async Task<Resultado> DarDeBajaAsync(int id, string motivo, string usuarioId)
    {
        var estudiante = await (await VisiblesAsync()).FirstOrDefaultAsync(e => e.Id == id);
        if (estudiante is null)
        {
            return Resultado.Error("El estudiante no existe.");
        }

        var alcance = await _acceso.ObtenerAsync();
        if (!alcance.PuedeModificarSede(estudiante.SedeId))
        {
            return Resultado.Error("No tiene permiso para dar de baja estudiantes de esa sede.");
        }

        if (!estudiante.Activo)
        {
            return Resultado.Ok();
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Error("Indique el motivo de la baja.");
        }

        // Al dar de baja se retiran sus matrículas activas, para liberar los cupos.
        // Las notas registradas se conservan.
        var activas = await _db.Matriculas
            .Where(m => m.EstudianteId == id && m.Estado == Models.Enums.EstadoMatricula.Activa)
            .ToListAsync();
        foreach (var matricula in activas)
        {
            matricula.Estado = Models.Enums.EstadoMatricula.Retirada;
            matricula.FechaRetiro = DateTime.Now;
            matricula.RetiradaPorId = usuarioId;
        }

        // Baja lógica: el registro y su historial se conservan.
        estudiante.Activo = false;
        estudiante.FechaBaja = DateTime.Now;
        estudiante.MotivoBaja = motivo.Trim();
        estudiante.BajaPorId = usuarioId;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> ReactivarAsync(int id)
    {
        var estudiante = await (await VisiblesAsync()).FirstOrDefaultAsync(e => e.Id == id);
        if (estudiante is null)
        {
            return Resultado.Error("El estudiante no existe.");
        }

        var alcance = await _acceso.ObtenerAsync();
        if (!alcance.PuedeModificarSede(estudiante.SedeId))
        {
            return Resultado.Error("No tiene permiso para modificar estudiantes de esa sede.");
        }

        estudiante.Activo = true;
        estudiante.FechaBaja = null;
        estudiante.MotivoBaja = null;
        estudiante.BajaPorId = null;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<List<OpcionSede>> SedesConsultablesAsync()
    {
        var sedes = (await _acceso.ObtenerAsync()).SedesLectura;
        return await OpcionesAsync(sedes);
    }

    /// <inheritdoc />
    public async Task<List<OpcionSede>> SedesModificablesAsync()
    {
        var sedes = (await _acceso.ObtenerAsync()).SedesEscritura;
        return await OpcionesAsync(sedes);
    }

    /// <summary>Convierte una lista de sedes (null = todas) en opciones con Id y nombre, solo sedes activas.</summary>
    private async Task<List<OpcionSede>> OpcionesAsync(IReadOnlyList<int>? sedes)
    {
        var consulta = _db.Sedes.AsNoTracking().Where(s => s.Activa);
        if (sedes is not null)
        {
            consulta = consulta.Where(s => sedes.Contains(s.Id));
        }

        return await consulta.OrderBy(s => s.Id).Select(s => new OpcionSede { Id = s.Id, Nombre = s.Nombre }).ToListAsync();
    }

    /// <summary>Condiciones de aceptación de RF-001: nombre, cédula y sede obligatorios; cédula sin duplicar.</summary>
    private async Task<Resultado> ValidarAsync(DatosEstudiante datos, string cedula, int? idActual)
    {
        var resultado = new Resultado();

        if (Cedulas.Validar(cedula) is string errorCedula)
        {
            resultado.Errores.Add(errorCedula);
        }

        if (string.IsNullOrWhiteSpace(datos.NombreCompleto))
        {
            resultado.Errores.Add("Ingrese el nombre completo.");
        }

        if (!datos.ConsentimientoDatos)
        {
            resultado.Errores.Add("Confirme que el estudiante (o su encargado legal) autorizó el uso de sus datos personales (Ley 8968).");
        }

        var alcance = await _acceso.ObtenerAsync();
        var sedeValida = await _db.Sedes.AnyAsync(s => s.Id == datos.SedeId && s.Activa);
        if (!sedeValida)
        {
            resultado.Errores.Add("Seleccione la sede del estudiante.");
        }
        else if (!alcance.PuedeModificarSede(datos.SedeId))
        {
            resultado.Errores.Add("No tiene permiso para registrar estudiantes en esa sede.");
        }

        if (cedula.Length > 0)
        {
            var existente = await _db.Estudiantes.AsNoTracking()
                .Where(e => e.Cedula == cedula && e.Id != (idActual ?? 0))
                .Select(e => new { e.NombreCompleto, e.Activo })
                .FirstOrDefaultAsync();

            if (existente is not null)
            {
                resultado.Errores.Add(existente.Activo
                    ? $"Ya existe un estudiante con la cédula {cedula}: {existente.NombreCompleto}."
                    : $"Ya existe un estudiante con la cédula {cedula} ({existente.NombreCompleto}), dado de baja. Búsquelo y reactívelo.");
            }
        }

        return resultado;
    }

    /// <summary>Guarda; devuelve false si la base de datos rechazó una cédula repetida (dos registros a la vez).</summary>
    private async Task<bool> GuardarAsync(string cedula, int? idActual)
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            var repetida = await _db.Estudiantes.AsNoTracking()
                .AnyAsync(e => e.Cedula == cedula && e.Id != (idActual ?? 0));
            if (repetida)
            {
                return false;
            }

            throw;
        }
    }

    /// <summary>Mensaje para una cédula que ya está registrada.</summary>
    private static string MensajeCedulaRepetida(string cedula) => $"Ya existe un estudiante con la cédula {cedula}.";

    /// <summary>Quita espacios sobrantes; un texto vacío se guarda como null.</summary>
    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
