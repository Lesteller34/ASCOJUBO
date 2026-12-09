namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Grupo de un curso en una sede y un período (RF-004), con cupo máximo y horario.
/// El profesor se asigna aparte (RF-005).
/// </summary>
public class Grupo
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Código del grupo, único dentro del período (por ejemplo «ING-01-G1»).</summary>
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Curso que se imparte en el grupo.</summary>
    public int CursoId { get; set; }
    /// <summary>Navegación al curso.</summary>
    public Curso Curso { get; set; } = null!;

    /// <summary>Sede donde se imparte.</summary>
    public int SedeId { get; set; }
    /// <summary>Navegación a la sede.</summary>
    public Sede Sede { get; set; } = null!;

    /// <summary>Período lectivo del grupo.</summary>
    public int PeriodoId { get; set; }
    /// <summary>Navegación al período.</summary>
    public Periodo Periodo { get; set; } = null!;

    /// <summary>Profesor asignado (nulo mientras no se asigne).</summary>
    public int? ProfesorId { get; set; }
    /// <summary>Navegación al profesor.</summary>
    public Profesor? Profesor { get; set; }

    /// <summary>Máximo de estudiantes con matrícula activa.</summary>
    public int CupoMaximo { get; set; }

    /// <summary>Un grupo cerrado no recibe matrículas nuevas.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Bloques de horario semanal.</summary>
    public ICollection<HorarioGrupo> Horarios { get; set; } = new List<HorarioGrupo>();
    /// <summary>Matrículas del grupo (activas y retiradas).</summary>
    public ICollection<Matricula> Matriculas { get; set; } = new List<Matricula>();
}

/// <summary>Un bloque del horario semanal de un grupo.</summary>
public class HorarioGrupo
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }
    /// <summary>Grupo al que pertenece el horario.</summary>
    public int GrupoId { get; set; }
    /// <summary>Navegación al grupo.</summary>
    public Grupo Grupo { get; set; } = null!;
    /// <summary>Día de la semana.</summary>
    public DayOfWeek DiaSemana { get; set; }
    /// <summary>Hora de inicio.</summary>
    public TimeOnly HoraInicio { get; set; }
    /// <summary>Hora de fin.</summary>
    public TimeOnly HoraFin { get; set; }
}
