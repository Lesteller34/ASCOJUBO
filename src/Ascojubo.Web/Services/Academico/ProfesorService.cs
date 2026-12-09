using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Filtros de la lista de profesores: texto, sede, curso, estado y página.</summary>
public sealed record FiltroProfesores(string? Buscar, int? SedeId, int? CursoId, bool? Activo, int Pagina);

/// <summary>Fila de la lista de profesores, con sus sedes y cursos como texto.</summary>
public sealed record ProfesorListaItem(
    int Id, string Cedula, string NombreCompleto, string Sedes, string Cursos, bool Activo,
    string? CuentaUsuario, bool PuedeModificar);

/// <summary>Ficha completa de un profesor, con los Id de sus sedes y cursos para el formulario.</summary>
public sealed record ProfesorDetalle(
    int Id, string Cedula, string NombreCompleto, string? Correo, string? Telefono, int MaxGrupos, bool Activo,
    IReadOnlyList<int> SedeIds, string Sedes, IReadOnlyList<int> CursoIds, string Cursos,
    string? UsuarioId, string? CuentaUsuario, DateTime FechaRegistro, bool PuedeModificar);

/// <summary>Datos que se capturan en el formulario de profesor.</summary>
public sealed record DatosProfesor(
    string Cedula, string NombreCompleto, string? Correo, string? Telefono, int MaxGrupos,
    IReadOnlyCollection<int> SedeIds, IReadOnlyCollection<int> CursoIds, string? UsuarioId);

/// <summary>Registro y gestión de profesores (RF-002), con filtro por sede en el servidor.</summary>
public interface IProfesorService
{
    /// <summary>Lista paginada de los profesores visibles para el usuario.</summary>
    Task<Pagina<ProfesorListaItem>> ListarAsync(FiltroProfesores filtro);
    /// <summary>Ficha de un profesor, o null si no existe o está fuera del alcance.</summary>
    Task<ProfesorDetalle?> ObtenerAsync(int id);
    /// <summary>Registra un profesor nuevo; devuelve el resultado y el Id creado.</summary>
    Task<(Resultado Resultado, int? Id)> CrearAsync(DatosProfesor datos);
    /// <summary>Modifica los datos, sedes y cursos de un profesor.</summary>
    Task<Resultado> EditarAsync(int id, DatosProfesor datos);
    /// <summary>Activa o desactiva a un profesor.</summary>
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);
    /// <summary>Cuentas con rol Docente que todavía no están vinculadas a otro profesor.</summary>
    Task<List<SelectListItem>> CuentasDocentesDisponiblesAsync(int? profesorId);
}

/// <summary>
/// RF-002: un profesor imparte al menos un curso e indica en qué sede o sedes trabaja.
/// Un usuario con alcance por sede ve a los profesores de sus sedes y solo modifica a los que
/// trabajan únicamente en sedes que él puede modificar.
/// </summary>
public class ProfesorService : IProfesorService
{
    /// <summary>Valor más alto que se acepta como máximo de grupos por período.</summary>
    public const int MaximoGruposPermitido = 20;

    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public ProfesorService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <summary>Profesores que trabajan en al menos una sede que el usuario puede consultar.</summary>
    private async Task<IQueryable<Profesor>> VisiblesAsync()
    {
        var sedes = (await _acceso.ObtenerAsync()).SedesLectura;
        var consulta = _db.Profesores.AsQueryable();
        return sedes is null ? consulta : consulta.Where(p => p.Sedes.Any(ps => sedes.Contains(ps.SedeId)));
    }

    /// <summary>Solo se modifica un profesor si todas sus sedes están en el alcance de escritura del usuario.</summary>
    private static bool PuedeModificar(AlcanceUsuario alcance, IReadOnlyCollection<int> sedesDelProfesor) =>
        sedesDelProfesor.Count > 0 && sedesDelProfesor.All(alcance.PuedeModificarSede);

    /// <inheritdoc />
    public async Task<Pagina<ProfesorListaItem>> ListarAsync(FiltroProfesores filtro)
    {
        var alcance = await _acceso.ObtenerAsync();
        var consulta = (await VisiblesAsync()).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            var cedula = Cedulas.Normalizar(texto);
            consulta = cedula.Length > 0
                ? consulta.Where(p => p.NombreCompleto.Contains(texto) || p.Cedula.Contains(cedula))
                : consulta.Where(p => p.NombreCompleto.Contains(texto));
        }

        if (filtro.SedeId is int sedeId)
        {
            consulta = consulta.Where(p => p.Sedes.Any(ps => ps.SedeId == sedeId));
        }

        if (filtro.CursoId is int cursoId)
        {
            consulta = consulta.Where(p => p.Cursos.Any(pc => pc.CursoId == cursoId));
        }

        if (filtro.Activo is bool activo)
        {
            consulta = consulta.Where(p => p.Activo == activo);
        }

        var pagina = Paginacion.Normalizar(filtro.Pagina);
        var total = await consulta.CountAsync();
        var datos = await consulta
            .OrderBy(p => p.NombreCompleto)
            .Skip((pagina - 1) * Paginacion.TamanoPagina)
            .Take(Paginacion.TamanoPagina)
            .Select(p => new
            {
                p.Id, p.Cedula, p.NombreCompleto, p.Activo,
                Cuenta = p.Usuario != null ? p.Usuario.Email : null,
                SedeIds = p.Sedes.Select(s => s.SedeId).ToList(),
                Sedes = p.Sedes.OrderBy(s => s.SedeId).Select(s => s.Sede.Nombre).ToList(),
                Cursos = p.Cursos.OrderBy(c => c.Curso.Nombre).Select(c => c.Curso.Nombre).ToList()
            })
            .ToListAsync();

        var items = datos.Select(p => new ProfesorListaItem(
                p.Id, p.Cedula, p.NombreCompleto, string.Join(", ", p.Sedes), string.Join(", ", p.Cursos),
                p.Activo, p.Cuenta, PuedeModificar(alcance, p.SedeIds)))
            .ToList();

        return new Pagina<ProfesorListaItem>(items, total, pagina, Paginacion.TamanoPagina);
    }

    /// <inheritdoc />
    public async Task<ProfesorDetalle?> ObtenerAsync(int id)
    {
        var alcance = await _acceso.ObtenerAsync();
        var p = await (await VisiblesAsync()).AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Cedula, x.NombreCompleto, x.Correo, x.Telefono, x.MaxGrupos, x.Activo, x.UsuarioId, x.FechaRegistro,
                Cuenta = x.Usuario != null ? x.Usuario.Email : null,
                SedeIds = x.Sedes.Select(s => s.SedeId).ToList(),
                Sedes = x.Sedes.OrderBy(s => s.SedeId).Select(s => s.Sede.Nombre).ToList(),
                CursoIds = x.Cursos.Select(c => c.CursoId).ToList(),
                Cursos = x.Cursos.OrderBy(c => c.Curso.Nombre).Select(c => c.Curso.Nombre).ToList()
            })
            .FirstOrDefaultAsync();

        return p is null
            ? null
            : new ProfesorDetalle(p.Id, p.Cedula, p.NombreCompleto, p.Correo, p.Telefono, p.MaxGrupos, p.Activo,
                p.SedeIds, string.Join(", ", p.Sedes), p.CursoIds, string.Join(", ", p.Cursos),
                p.UsuarioId, p.Cuenta, p.FechaRegistro, PuedeModificar(alcance, p.SedeIds));
    }

    /// <inheritdoc />
    public async Task<(Resultado Resultado, int? Id)> CrearAsync(DatosProfesor datos)
    {
        var cedula = Cedulas.Normalizar(datos.Cedula);
        var validacion = await ValidarAsync(datos, cedula, idActual: null);
        if (!validacion.Exito)
        {
            return (validacion, null);
        }

        var profesor = new Profesor
        {
            Cedula = cedula,
            NombreCompleto = datos.NombreCompleto.Trim(),
            Correo = Limpiar(datos.Correo),
            Telefono = Limpiar(datos.Telefono),
            MaxGrupos = datos.MaxGrupos,
            UsuarioId = string.IsNullOrEmpty(datos.UsuarioId) ? null : datos.UsuarioId,
            Activo = true,
            FechaRegistro = DateTime.Now
        };

        foreach (var sedeId in datos.SedeIds.Distinct())
        {
            profesor.Sedes.Add(new ProfesorSede { SedeId = sedeId });
        }

        foreach (var cursoId in datos.CursoIds.Distinct())
        {
            profesor.Cursos.Add(new ProfesorCurso { CursoId = cursoId });
        }

        _db.Profesores.Add(profesor);
        await _db.SaveChangesAsync();
        return (Resultado.Ok(), profesor.Id);
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarAsync(int id, DatosProfesor datos)
    {
        var profesor = await (await VisiblesAsync())
            .Include(p => p.Sedes)
            .Include(p => p.Cursos)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (profesor is null)
        {
            return Resultado.Error("El profesor no existe.");
        }

        var alcance = await _acceso.ObtenerAsync();
        if (!PuedeModificar(alcance, profesor.Sedes.Select(s => s.SedeId).ToList()))
        {
            return Resultado.Error("No tiene permiso para modificar a este profesor: también trabaja en sedes que usted no administra.");
        }

        var cedula = Cedulas.Normalizar(datos.Cedula);
        var validacion = await ValidarAsync(datos, cedula, idActual: id);
        if (!validacion.Exito)
        {
            return validacion;
        }

        profesor.Cedula = cedula;
        profesor.NombreCompleto = datos.NombreCompleto.Trim();
        profesor.Correo = Limpiar(datos.Correo);
        profesor.Telefono = Limpiar(datos.Telefono);
        profesor.MaxGrupos = datos.MaxGrupos;
        profesor.UsuarioId = string.IsNullOrEmpty(datos.UsuarioId) ? null : datos.UsuarioId;

        var sedesNuevas = datos.SedeIds.Distinct().ToList();
        foreach (var quitar in profesor.Sedes.Where(s => !sedesNuevas.Contains(s.SedeId)).ToList())
        {
            profesor.Sedes.Remove(quitar);
        }

        foreach (var sedeId in sedesNuevas.Where(n => profesor.Sedes.All(s => s.SedeId != n)))
        {
            profesor.Sedes.Add(new ProfesorSede { ProfesorId = profesor.Id, SedeId = sedeId });
        }

        var cursosNuevos = datos.CursoIds.Distinct().ToList();
        foreach (var quitar in profesor.Cursos.Where(c => !cursosNuevos.Contains(c.CursoId)).ToList())
        {
            profesor.Cursos.Remove(quitar);
        }

        foreach (var cursoId in cursosNuevos.Where(n => profesor.Cursos.All(c => c.CursoId != n)))
        {
            profesor.Cursos.Add(new ProfesorCurso { ProfesorId = profesor.Id, CursoId = cursoId });
        }

        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        var profesor = await (await VisiblesAsync()).Include(p => p.Sedes).FirstOrDefaultAsync(p => p.Id == id);
        if (profesor is null)
        {
            return Resultado.Error("El profesor no existe.");
        }

        var alcance = await _acceso.ObtenerAsync();
        if (!PuedeModificar(alcance, profesor.Sedes.Select(s => s.SedeId).ToList()))
        {
            return Resultado.Error("No tiene permiso para modificar a este profesor.");
        }

        profesor.Activo = activo;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <summary>Cuentas activas con un rol de alcance «Solo sus grupos» (Docente) que no estén vinculadas a otro profesor.</summary>
    public async Task<List<SelectListItem>> CuentasDocentesDisponiblesAsync(int? profesorId)
    {
        var cuentas = await _db.Users.AsNoTracking()
            .Where(u => u.Activo && u.UsuarioRoles.Any(ur => ur.Rol.AlcanceLectura == AlcanceSede.GruposPropios))
            .Where(u => !_db.Profesores.Any(p => p.UsuarioId == u.Id && p.Id != (profesorId ?? 0)))
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new { u.Id, u.NombreCompleto, u.Email })
            .ToListAsync();

        return cuentas.Select(c => new SelectListItem($"{c.NombreCompleto} ({c.Email})", c.Id)).ToList();
    }

    /// <summary>Valida cédula única, nombre, máximo de grupos, al menos una sede y un curso, y la cuenta Docente.</summary>
    private async Task<Resultado> ValidarAsync(DatosProfesor datos, string cedula, int? idActual)
    {
        var resultado = new Resultado();
        var alcance = await _acceso.ObtenerAsync();

        if (Cedulas.Validar(cedula) is string errorCedula)
        {
            resultado.Errores.Add(errorCedula);
        }
        else if (await _db.Profesores.AnyAsync(p => p.Cedula == cedula && p.Id != (idActual ?? 0)))
        {
            resultado.Errores.Add($"Ya existe un profesor con la cédula {cedula}.");
        }

        if (string.IsNullOrWhiteSpace(datos.NombreCompleto))
        {
            resultado.Errores.Add("Ingrese el nombre completo.");
        }

        if (datos.MaxGrupos is < 1 or > MaximoGruposPermitido)
        {
            resultado.Errores.Add($"El máximo de grupos debe estar entre 1 y {MaximoGruposPermitido}.");
        }

        // RF-002: indicar en qué sede o sedes imparte.
        var sedeIds = datos.SedeIds.Distinct().ToList();
        var sedesValidas = await _db.Sedes.CountAsync(s => sedeIds.Contains(s.Id) && s.Activa);
        if (sedeIds.Count == 0)
        {
            resultado.Errores.Add("Seleccione al menos una sede donde imparte.");
        }
        else if (sedesValidas != sedeIds.Count)
        {
            resultado.Errores.Add("Alguna de las sedes seleccionadas no es válida.");
        }
        else if (!sedeIds.All(alcance.PuedeModificarSede))
        {
            resultado.Errores.Add("Solo puede asignar sedes que usted administra.");
        }

        // RF-002: al menos un curso asociado.
        var cursoIds = datos.CursoIds.Distinct().ToList();
        var cursosValidos = await _db.Cursos.CountAsync(c => cursoIds.Contains(c.Id) && c.Activo);
        if (cursoIds.Count == 0)
        {
            resultado.Errores.Add("Asocie al menos un curso que imparte.");
        }
        else if (cursosValidos != cursoIds.Count)
        {
            resultado.Errores.Add("Alguno de los cursos seleccionados no es válido o está inactivo.");
        }

        if (!string.IsNullOrEmpty(datos.UsuarioId))
        {
            var esCuentaDocente = await _db.Users.AnyAsync(u => u.Id == datos.UsuarioId && u.Activo
                && u.UsuarioRoles.Any(ur => ur.Rol.AlcanceLectura == AlcanceSede.GruposPropios));
            var yaVinculada = await _db.Profesores.AnyAsync(p => p.UsuarioId == datos.UsuarioId && p.Id != (idActual ?? 0));

            if (!esCuentaDocente)
            {
                resultado.Errores.Add("La cuenta seleccionada no es una cuenta activa con rol Docente.");
            }
            else if (yaVinculada)
            {
                resultado.Errores.Add("La cuenta seleccionada ya está vinculada a otro profesor.");
            }
        }

        return resultado;
    }

    /// <summary>Quita espacios sobrantes; un texto vacío se guarda como null.</summary>
    private static string? Limpiar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
