using Ascojubo.Web.Data;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Filtros de la lista de cursos: texto, tipo y estado.</summary>
public sealed record FiltroCursos(string? Buscar, TipoCurso? Tipo, bool? Activo);

/// <summary>Fila del catálogo de cursos, con la cantidad de profesores que lo imparten.</summary>
public sealed record CursoListaItem(
    int Id, string Codigo, string Nombre, TipoCurso Tipo, decimal NotaMinima, bool Activo, int CantidadProfesores);

/// <summary>Datos del formulario de curso.</summary>
public sealed record DatosCurso(string Codigo, string Nombre, TipoCurso Tipo, string? Descripcion, decimal NotaMinima);

/// <summary>Curso para listas desplegables.</summary>
public sealed record OpcionCurso(int Id, string Codigo, string Nombre);

/// <summary>Materia de un curso; TieneNotas impide borrarla si ya hay notas registradas.</summary>
public sealed record MateriaItem(int Id, string Nombre, int Orden, bool TieneNotas);

/// <summary>Curso con sus materias y requisitos previos (pantalla de detalle del curso).</summary>
public sealed record CursoDetalle(
    int Id, string Codigo, string Nombre, TipoCurso Tipo, string? Descripcion, decimal NotaMinima, bool Activo,
    IReadOnlyList<MateriaItem> Materias, IReadOnlyList<OpcionCurso> Requisitos, IReadOnlyList<OpcionCurso> PosiblesRequisitos);

/// <summary>Catálogo de cursos, materias y requisitos previos (RF-004).</summary>
public interface ICursoService
{
    /// <summary>¿El usuario puede modificar el catálogo? (solo roles con escritura en todas las sedes).</summary>
    Task<bool> PuedeAdministrarCatalogoAsync();
    /// <summary>Cursos del catálogo con los filtros aplicados.</summary>
    Task<List<CursoListaItem>> ListarAsync(FiltroCursos filtro);
    /// <summary>Un curso por su Id, o null si no existe.</summary>
    Task<Curso?> ObtenerAsync(int id);
    /// <summary>Crea un curso con código único.</summary>
    Task<Resultado> CrearAsync(DatosCurso datos);
    /// <summary>Modifica los datos de un curso.</summary>
    Task<Resultado> EditarAsync(int id, DatosCurso datos);
    /// <summary>Activa o desactiva un curso.</summary>
    Task<Resultado> CambiarEstadoAsync(int id, bool activo);
    /// <summary>Cursos activos para listas desplegables.</summary>
    Task<List<OpcionCurso>> ActivosAsync();

    // ---- Materias y requisitos previos (RF-006, RF-007) ----
    /// <summary>Curso con sus materias, requisitos y los cursos que se pueden agregar como requisito.</summary>
    Task<CursoDetalle?> ObtenerDetalleAsync(int id);
    /// <summary>Agrega una materia al final de la lista del curso.</summary>
    Task<Resultado> AgregarMateriaAsync(int cursoId, string nombre);
    /// <summary>Elimina una materia que todavía no tiene notas.</summary>
    Task<Resultado> EliminarMateriaAsync(int materiaId);
    /// <summary>Agrega un requisito previo, sin permitir ciclos (A requiere B y B requiere A).</summary>
    Task<Resultado> AgregarRequisitoAsync(int cursoId, int requisitoCursoId);
    /// <summary>Quita un requisito previo.</summary>
    Task<Resultado> QuitarRequisitoAsync(int cursoId, int requisitoCursoId);
}

/// <summary>
/// Catálogo de cursos, común a todas las sedes. Como no pertenece a una sede, solo lo modifica
/// un rol con alcance de modificación «Todas las sedes»; el Administrador de Sede lo consulta.
/// </summary>
public class CursoService : ICursoService
{
    // Base de datos y alcance por sede del usuario actual.
    private readonly AppDbContext _db;
    private readonly IAccesoSedeService _acceso;

    /// <summary>Recibe la base de datos y el servicio de alcance por sede.</summary>
    public CursoService(AppDbContext db, IAccesoSedeService acceso)
    {
        _db = db;
        _acceso = acceso;
    }

    /// <inheritdoc />
    public async Task<bool> PuedeAdministrarCatalogoAsync() => (await _acceso.ObtenerAsync()).EscrituraGlobal;

    /// <inheritdoc />
    public async Task<List<CursoListaItem>> ListarAsync(FiltroCursos filtro)
    {
        var consulta = _db.Cursos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            consulta = consulta.Where(c => c.Nombre.Contains(texto) || c.Codigo.Contains(texto));
        }

        if (filtro.Tipo is TipoCurso tipo)
        {
            consulta = consulta.Where(c => c.Tipo == tipo);
        }

        if (filtro.Activo is bool activo)
        {
            consulta = consulta.Where(c => c.Activo == activo);
        }

        return await consulta
            .OrderBy(c => c.Nombre)
            .Select(c => new CursoListaItem(c.Id, c.Codigo, c.Nombre, c.Tipo, c.NotaMinima, c.Activo, c.ProfesorCursos.Count))
            .ToListAsync();
    }

    /// <inheritdoc />
    public Task<Curso?> ObtenerAsync(int id) => _db.Cursos.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

    /// <inheritdoc />
    public async Task<Resultado> CrearAsync(DatosCurso datos)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        var codigo = NormalizarCodigo(datos.Codigo);
        var validacion = await ValidarAsync(datos, codigo, idActual: null);
        if (!validacion.Exito)
        {
            return validacion;
        }

        _db.Cursos.Add(new Curso
        {
            Codigo = codigo,
            Nombre = datos.Nombre.Trim(),
            Tipo = datos.Tipo,
            Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim(),
            NotaMinima = datos.NotaMinima,
            Activo = true
        });
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> EditarAsync(int id, DatosCurso datos)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        var curso = await _db.Cursos.FirstOrDefaultAsync(c => c.Id == id);
        if (curso is null)
        {
            return Resultado.Error("El curso no existe.");
        }

        var codigo = NormalizarCodigo(datos.Codigo);
        var validacion = await ValidarAsync(datos, codigo, idActual: id);
        if (!validacion.Exito)
        {
            return validacion;
        }

        curso.Codigo = codigo;
        curso.Nombre = datos.Nombre.Trim();
        curso.Tipo = datos.Tipo;
        curso.Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim();
        curso.NotaMinima = datos.NotaMinima;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> CambiarEstadoAsync(int id, bool activo)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        var curso = await _db.Cursos.FirstOrDefaultAsync(c => c.Id == id);
        if (curso is null)
        {
            return Resultado.Error("El curso no existe.");
        }

        // Un curso inactivo deja de ofrecerse, pero conserva su historial y sus profesores.
        curso.Activo = activo;
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<List<OpcionCurso>> ActivosAsync() =>
        await _db.Cursos.AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .Select(c => new OpcionCurso(c.Id, c.Codigo, c.Nombre))
            .ToListAsync();

    /// <inheritdoc />
    public async Task<CursoDetalle?> ObtenerDetalleAsync(int id)
    {
        var curso = await _db.Cursos.AsNoTracking()
            .Include(c => c.Materias)
            .Include(c => c.Requisitos).ThenInclude(r => r.Requisito)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (curso is null)
        {
            return null;
        }

        // Materias que ya tienen notas: no se pueden eliminar (romperían el expediente).
        var materiaIds = curso.Materias.Select(m => m.Id).ToList();
        var conNotas = await _db.Calificaciones
            .Where(c => materiaIds.Contains(c.MateriaId))
            .Select(c => c.MateriaId)
            .Distinct()
            .ToListAsync();

        var requisitos = curso.Requisitos
            .Select(r => new OpcionCurso(r.Requisito.Id, r.Requisito.Codigo, r.Requisito.Nombre))
            .OrderBy(r => r.Nombre)
            .ToList();

        // Posibles requisitos: cursos activos distintos de este y que aún no son requisito.
        var yaRequisitos = requisitos.Select(r => r.Id).ToList();
        var posibles = (await ActivosAsync())
            .Where(c => c.Id != id && !yaRequisitos.Contains(c.Id))
            .ToList();

        return new CursoDetalle(
            curso.Id, curso.Codigo, curso.Nombre, curso.Tipo, curso.Descripcion, curso.NotaMinima, curso.Activo,
            curso.Materias.OrderBy(m => m.Orden).Select(m => new MateriaItem(m.Id, m.Nombre, m.Orden, conNotas.Contains(m.Id))).ToList(),
            requisitos, posibles);
    }

    /// <inheritdoc />
    public async Task<Resultado> AgregarMateriaAsync(int cursoId, string nombre)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        nombre = (nombre ?? string.Empty).Trim();
        if (nombre.Length is 0 or > 150)
        {
            return Resultado.Error("Ingrese el nombre de la materia (máximo 150 caracteres).");
        }

        if (!await _db.Cursos.AnyAsync(c => c.Id == cursoId))
        {
            return Resultado.Error("El curso no existe.");
        }

        if (await _db.Materias.AnyAsync(m => m.CursoId == cursoId && m.Nombre == nombre))
        {
            return Resultado.Error($"El curso ya tiene una materia llamada «{nombre}».");
        }

        // La materia nueva queda al final de la lista.
        var orden = await _db.Materias.Where(m => m.CursoId == cursoId).Select(m => (int?)m.Orden).MaxAsync() ?? 0;
        _db.Materias.Add(new Materia { CursoId = cursoId, Nombre = nombre, Orden = orden + 1 });
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> EliminarMateriaAsync(int materiaId)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        var materia = await _db.Materias.FirstOrDefaultAsync(m => m.Id == materiaId);
        if (materia is null)
        {
            return Resultado.Error("La materia no existe.");
        }

        // Si ya hay notas registradas, eliminarla cambiaría expedientes y certificados.
        if (await _db.Calificaciones.AnyAsync(c => c.MateriaId == materiaId))
        {
            return Resultado.Error($"La materia «{materia.Nombre}» ya tiene notas registradas y no se puede eliminar.");
        }

        _db.Materias.Remove(materia);
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> AgregarRequisitoAsync(int cursoId, int requisitoCursoId)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        if (cursoId == requisitoCursoId)
        {
            return Resultado.Error("Un curso no puede ser requisito de sí mismo.");
        }

        var existen = await _db.Cursos.CountAsync(c => c.Id == cursoId || c.Id == requisitoCursoId);
        if (existen != 2)
        {
            return Resultado.Error("Seleccione un curso válido.");
        }

        if (await _db.CursoRequisitos.AnyAsync(r => r.CursoId == cursoId && r.RequisitoCursoId == requisitoCursoId))
        {
            return Resultado.Ok();
        }

        // Evitar ciclos: si el requisito (directa o indirectamente) exige este mismo curso,
        // ningún estudiante podría matricular ninguno de los dos.
        if (await ExigeAsync(requisitoCursoId, cursoId))
        {
            return Resultado.Error("No se puede agregar: ese curso ya exige (directa o indirectamente) el curso actual, y se formaría un ciclo.");
        }

        _db.CursoRequisitos.Add(new CursoRequisito { CursoId = cursoId, RequisitoCursoId = requisitoCursoId });
        await _db.SaveChangesAsync();
        return Resultado.Ok();
    }

    /// <inheritdoc />
    public async Task<Resultado> QuitarRequisitoAsync(int cursoId, int requisitoCursoId)
    {
        if (!await PuedeAdministrarCatalogoAsync())
        {
            return Resultado.Error("Solo un rol con alcance en todas las sedes puede modificar el catálogo de cursos.");
        }

        var requisito = await _db.CursoRequisitos.FirstOrDefaultAsync(r => r.CursoId == cursoId && r.RequisitoCursoId == requisitoCursoId);
        if (requisito is not null)
        {
            _db.CursoRequisitos.Remove(requisito);
            await _db.SaveChangesAsync();
        }

        return Resultado.Ok();
    }

    /// <summary>¿El curso <paramref name="origen"/> exige, directa o indirectamente, el curso <paramref name="buscado"/>?</summary>
    private async Task<bool> ExigeAsync(int origen, int buscado)
    {
        // Se carga el grafo completo de requisitos (es pequeño) y se recorre en anchura.
        var aristas = await _db.CursoRequisitos.AsNoTracking()
            .Select(r => new { r.CursoId, r.RequisitoCursoId })
            .ToListAsync();

        var pendientes = new Queue<int>(new[] { origen });
        var visitados = new HashSet<int>();
        while (pendientes.Count > 0)
        {
            var actual = pendientes.Dequeue();
            if (actual == buscado)
            {
                return true;
            }

            if (!visitados.Add(actual))
            {
                continue;
            }

            foreach (var siguiente in aristas.Where(a => a.CursoId == actual).Select(a => a.RequisitoCursoId))
            {
                pendientes.Enqueue(siguiente);
            }
        }

        return false;
    }

    /// <summary>Valida código y nombre obligatorios, código único y nota mínima entre 0 y 100.</summary>
    private async Task<Resultado> ValidarAsync(DatosCurso datos, string codigo, int? idActual)
    {
        var resultado = new Resultado();

        if (codigo.Length is < 2 or > 20)
        {
            resultado.Errores.Add("El código debe tener entre 2 y 20 caracteres.");
        }
        else if (await _db.Cursos.AnyAsync(c => c.Codigo == codigo && c.Id != (idActual ?? 0)))
        {
            resultado.Errores.Add($"Ya existe un curso con el código {codigo}.");
        }

        if (string.IsNullOrWhiteSpace(datos.Nombre))
        {
            resultado.Errores.Add("Ingrese el nombre del curso.");
        }

        if (datos.NotaMinima is < 0 or > 100)
        {
            resultado.Errores.Add("La nota mínima debe estar entre 0 y 100.");
        }

        return resultado;
    }

    /// <summary>Código en mayúsculas y sin espacios alrededor.</summary>
    private static string NormalizarCodigo(string? codigo) => (codigo ?? string.Empty).Trim().ToUpperInvariant();
}
