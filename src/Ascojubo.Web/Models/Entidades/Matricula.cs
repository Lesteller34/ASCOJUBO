using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Models.Entidades;

/// <summary>Matrícula de un estudiante en un grupo (RF-006). Un estudiante tiene a lo sumo una matrícula por grupo.</summary>
public class Matricula
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Estudiante matriculado.</summary>
    public int EstudianteId { get; set; }
    /// <summary>Navegación al estudiante.</summary>
    public Estudiante Estudiante { get; set; } = null!;

    /// <summary>Grupo en que se matriculó.</summary>
    public int GrupoId { get; set; }
    /// <summary>Navegación al grupo.</summary>
    public Grupo Grupo { get; set; } = null!;

    /// <summary>Activa o retirada.</summary>
    public EstadoMatricula Estado { get; set; } = EstadoMatricula.Activa;
    /// <summary>Fecha y hora de la matrícula.</summary>
    public DateTime FechaMatricula { get; set; } = DateTime.Now;
    /// <summary>Usuario que registró la matrícula.</summary>
    public string? RegistradaPorId { get; set; }
    /// <summary>Navegación al usuario que la registró.</summary>
    public Usuario? RegistradaPor { get; set; }

    /// <summary>Fecha del retiro, si lo hubo.</summary>
    public DateTime? FechaRetiro { get; set; }
    /// <summary>Usuario que registró el retiro.</summary>
    public string? RetiradaPorId { get; set; }
    /// <summary>Navegación al usuario que la retiró.</summary>
    public Usuario? RetiradaPor { get; set; }

    /// <summary>Notas por materia de esta matrícula.</summary>
    public ICollection<Calificacion> Calificaciones { get; set; } = new List<Calificacion>();
}

/// <summary>Nota de una materia dentro de una matrícula (expediente académico).</summary>
public class Calificacion
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Matrícula a la que pertenece la nota.</summary>
    public int MatriculaId { get; set; }
    /// <summary>Navegación a la matrícula.</summary>
    public Matricula Matricula { get; set; } = null!;

    /// <summary>Materia calificada.</summary>
    public int MateriaId { get; set; }
    /// <summary>Navegación a la materia.</summary>
    public Materia Materia { get; set; } = null!;

    /// <summary>Nota de 0 a 100, con dos decimales.</summary>
    public decimal Nota { get; set; }
    /// <summary>Fecha del último registro de la nota.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Now;
    /// <summary>Usuario que registró la nota.</summary>
    public string? RegistradaPorId { get; set; }
    /// <summary>Navegación al usuario que la registró.</summary>
    public Usuario? RegistradaPor { get; set; }
}
