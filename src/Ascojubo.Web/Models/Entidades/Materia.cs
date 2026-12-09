namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Materia (módulo o unidad) de un curso. El curso se aprueba cuando todas sus materias
/// tienen una nota igual o mayor que la nota mínima del curso.
/// </summary>
public class Materia
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }
    /// <summary>Curso al que pertenece la materia.</summary>
    public int CursoId { get; set; }
    /// <summary>Navegación al curso.</summary>
    public Curso Curso { get; set; } = null!;
    /// <summary>Nombre de la materia, por ejemplo «Inglés 1».</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Posición de la columna en la planilla de notas.</summary>
    public int Orden { get; set; }
}

/// <summary>Requisito previo: para matricular <see cref="Curso"/> se debe haber aprobado <see cref="Requisito"/>.</summary>
public class CursoRequisito
{
    /// <summary>Curso que tiene el requisito.</summary>
    public int CursoId { get; set; }
    /// <summary>Navegación a ese curso.</summary>
    public Curso Curso { get; set; } = null!;
    /// <summary>Curso que se debe aprobar antes.</summary>
    public int RequisitoCursoId { get; set; }
    /// <summary>Navegación al curso requisito.</summary>
    public Curso Requisito { get; set; } = null!;
}
