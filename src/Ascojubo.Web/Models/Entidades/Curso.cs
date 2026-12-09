using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Curso del catálogo, común a todas las sedes. Los grupos (por sede y período), las materias y
/// los requisitos previos se agregan en el módulo de cursos y grupos.
/// </summary>
public class Curso
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Código corto y único, por ejemplo "ING-01".</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Nombre del curso, por ejemplo «Inglés conversacional».</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Técnico, idioma u otro.</summary>
    public TipoCurso Tipo { get; set; }
    /// <summary>Descripción opcional del curso.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Nota mínima para aprobar cada materia del curso (0 a 100).</summary>
    public decimal NotaMinima { get; set; } = 70m;

    /// <summary>Un curso inactivo no se puede usar en grupos nuevos.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Profesores que pueden impartir el curso.</summary>
    public ICollection<ProfesorCurso> ProfesorCursos { get; set; } = new List<ProfesorCurso>();
    /// <summary>Materias del curso: son las columnas de la planilla de notas.</summary>
    public ICollection<Materia> Materias { get; set; } = new List<Materia>();

    /// <summary>Cursos que se deben haber aprobado antes de matricular este.</summary>
    public ICollection<CursoRequisito> Requisitos { get; set; } = new List<CursoRequisito>();
}
