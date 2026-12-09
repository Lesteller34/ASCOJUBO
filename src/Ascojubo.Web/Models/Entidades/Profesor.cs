namespace Ascojubo.Web.Models.Entidades;

/// <summary>
/// Profesor (RF-002): imparte al menos un curso, en una o varias sedes.
/// Si tiene cuenta con rol Docente, UsuarioId la vincula para que vea solo sus grupos.
/// </summary>
public class Profesor
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }
    /// <summary>Cédula normalizada, única.</summary>
    public string Cedula { get; set; } = string.Empty;
    /// <summary>Nombre y apellidos.</summary>
    public string NombreCompleto { get; set; } = string.Empty;
    /// <summary>Correo de contacto (opcional).</summary>
    public string? Correo { get; set; }
    /// <summary>Teléfono de contacto (opcional).</summary>
    public string? Telefono { get; set; }

    /// <summary>Máximo de grupos por período: al alcanzarlo, el sistema avisa (RF-005).</summary>
    public int MaxGrupos { get; set; } = 3;

    /// <summary>Falso si el profesor ya no trabaja en el centro.</summary>
    public bool Activo { get; set; } = true;
    /// <summary>Fecha de registro en el sistema.</summary>
    public DateTime FechaRegistro { get; set; } = DateTime.Now;

    /// <summary>Cuenta de usuario Docente vinculada (opcional).</summary>
    public string? UsuarioId { get; set; }
    /// <summary>Navegación a la cuenta vinculada.</summary>
    public Usuario? Usuario { get; set; }

    /// <summary>Sedes donde trabaja (al menos una).</summary>
    public ICollection<ProfesorSede> Sedes { get; set; } = new List<ProfesorSede>();
    /// <summary>Cursos que puede impartir (al menos uno).</summary>
    public ICollection<ProfesorCurso> Cursos { get; set; } = new List<ProfesorCurso>();
}

/// <summary>Sedes donde imparte un profesor.</summary>
public class ProfesorSede
{
    /// <summary>Profesor.</summary>
    public int ProfesorId { get; set; }
    /// <summary>Sede donde trabaja.</summary>
    public int SedeId { get; set; }

    /// <summary>Navegación al profesor.</summary>
    public Profesor Profesor { get; set; } = null!;
    /// <summary>Navegación a la sede.</summary>
    public Sede Sede { get; set; } = null!;
}

/// <summary>Cursos que puede impartir un profesor.</summary>
public class ProfesorCurso
{
    /// <summary>Profesor.</summary>
    public int ProfesorId { get; set; }
    /// <summary>Curso que puede impartir.</summary>
    public int CursoId { get; set; }

    /// <summary>Navegación al profesor.</summary>
    public Profesor Profesor { get; set; } = null!;
    /// <summary>Navegación al curso.</summary>
    public Curso Curso { get; set; } = null!;
}
