using System.ComponentModel.DataAnnotations;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.ViewModels.Academico;

// ---------- Detalle de curso (materias y requisitos) ----------

/// <summary>Pantalla de detalle de un curso: materias y requisitos previos.</summary>
public class CursoDetalleViewModel
{
    /// <summary>Curso con sus materias y requisitos.</summary>
    public CursoDetalle Curso { get; set; } = null!;

    /// <summary>Puede agregar o quitar materias y requisitos (alcance global y permiso de edición).</summary>
    public bool PuedeEditar { get; set; }
}

// ---------- Períodos ----------

/// <summary>Formulario de período lectivo.</summary>
public class PeriodoFormViewModel
{
    /// <summary>Id del período (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Nombre único del período.</summary>
    [Required(ErrorMessage = "Ingrese el nombre del período.")]
    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    [Display(Name = "Nombre (por ejemplo, 2027-I)")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Primer día del período.</summary>
    [Required(ErrorMessage = "Indique la fecha de inicio.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de inicio")]
    public DateTime? FechaInicio { get; set; }

    /// <summary>Último día del período.</summary>
    [Required(ErrorMessage = "Indique la fecha de fin.")]
    [DataType(DataType.Date)]
    [Display(Name = "Fecha de fin")]
    public DateTime? FechaFin { get; set; }
}

/// <summary>Pantalla de lista de períodos.</summary>
public class PeriodosIndexViewModel
{
    /// <summary>Períodos registrados.</summary>
    public List<PeriodoListaItem> Periodos { get; set; } = new();
    /// <summary>Muestra «Nuevo período».</summary>
    public bool PuedeCrear { get; set; }
    /// <summary>Muestra «Editar».</summary>
    public bool PuedeEditar { get; set; }
    /// <summary>Muestra «Desactivar» o «Activar».</summary>
    public bool PuedeDesactivar { get; set; }
}

// ---------- Grupos ----------

/// <summary>Pantalla Grupos: lista con filtros.</summary>
public class GruposIndexViewModel
{
    /// <summary>Texto buscado en código o curso.</summary>
    public string? Buscar { get; set; }
    /// <summary>Período filtrado.</summary>
    public int? PeriodoId { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }
    /// <summary>Curso filtrado.</summary>
    public int? CursoId { get; set; }

    /// <summary>"abiertos" (predeterminado), "cerrados" o "todos".</summary>
    public string Estado { get; set; } = "abiertos";

    /// <summary>Página de resultados.</summary>
    public Pagina<GrupoListaItem> Resultado { get; set; } = new(Array.Empty<GrupoListaItem>(), 0, 1, Paginacion.TamanoPagina);
    /// <summary>Períodos para el filtro.</summary>
    public List<SelectListItem> Periodos { get; set; } = new();
    /// <summary>Sedes para el filtro.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Cursos para el filtro.</summary>
    public List<OpcionCurso> Cursos { get; set; } = new();
    /// <summary>Muestra «Nuevo grupo».</summary>
    public bool PuedeCrear { get; set; }
    /// <summary>El Docente ve un aviso de que solo aparecen sus grupos.</summary>
    public bool EsDocente { get; set; }
}

/// <summary>Una fila del horario en el formulario (día y horas como texto «HH:mm»).</summary>
public class HorarioFilaViewModel
{
    /// <summary>Día de la semana (vacío = fila sin usar).</summary>
    public DayOfWeek? Dia { get; set; }
    /// <summary>Hora de inicio «HH:mm».</summary>
    public string? Inicio { get; set; }
    /// <summary>Hora de fin «HH:mm».</summary>
    public string? Fin { get; set; }
}

/// <summary>Formulario de grupo (RF-004).</summary>
public class GrupoFormViewModel
{
    /// <summary>Cantidad de filas de horario que muestra el formulario.</summary>
    public const int FilasHorario = 4;

    /// <summary>Id del grupo (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Código único dentro del período.</summary>
    [Required(ErrorMessage = "Ingrese el código del grupo.")]
    [StringLength(30, MinimumLength = 2, ErrorMessage = "Entre 2 y 30 caracteres.")]
    [Display(Name = "Código del grupo")]
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Curso que se imparte.</summary>
    [Required(ErrorMessage = "Seleccione el curso.")]
    [Display(Name = "Curso")]
    public int? CursoId { get; set; }

    /// <summary>Sede del grupo (solo sedes que el usuario modifica).</summary>
    [Required(ErrorMessage = "Seleccione la sede.")]
    [Display(Name = "Sede")]
    public int? SedeId { get; set; }

    /// <summary>Período lectivo.</summary>
    [Required(ErrorMessage = "Seleccione el período.")]
    [Display(Name = "Período")]
    public int? PeriodoId { get; set; }

    /// <summary>Máximo de estudiantes con matrícula activa.</summary>
    [Range(1, 200, ErrorMessage = "El cupo debe estar entre 1 y 200.")]
    [Display(Name = "Cupo máximo")]
    public int CupoMaximo { get; set; } = 25;

    /// <summary>Filas de horario semanal.</summary>
    public List<HorarioFilaViewModel> Horarios { get; set; } = new();

    /// <summary>Cursos para la lista desplegable.</summary>
    public List<OpcionCurso> Cursos { get; set; } = new();
    /// <summary>Sedes para la lista desplegable.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Períodos para la lista desplegable.</summary>
    public List<SelectListItem> Periodos { get; set; } = new();

    /// <summary>Completa hasta <see cref="FilasHorario"/> filas vacías para el formulario.</summary>
    public void CompletarFilasHorario()
    {
        while (Horarios.Count < FilasHorario)
        {
            Horarios.Add(new HorarioFilaViewModel());
        }
    }
}

/// <summary>Pantalla de detalle de un grupo.</summary>
public class GrupoDetalleViewModel
{
    /// <summary>Datos del grupo.</summary>
    public GrupoDetalle Grupo { get; set; } = null!;
    /// <summary>Estudiantes matriculados con su avance de notas.</summary>
    public List<MatriculadoItem> Matriculados { get; set; } = new();
    /// <summary>Profesores que pueden impartir el grupo.</summary>
    public List<SelectListItem> ProfesoresElegibles { get; set; } = new();

    /// <summary>Muestra «Editar grupo», «Cerrar» y «Abrir».</summary>
    public bool PuedeEditar { get; set; }
    /// <summary>Muestra el formulario para asignar profesor.</summary>
    public bool PuedeAsignarProfesor { get; set; }
    /// <summary>Muestra el formulario de matrícula por cédula.</summary>
    public bool PuedeMatricular { get; set; }
    /// <summary>Muestra el botón «Retirar» en cada matrícula.</summary>
    public bool PuedeRetirar { get; set; }

    /// <summary>Cuando el profesor elegido superaría su máximo: se pide confirmación.</summary>
    public int? ConfirmarProfesorId { get; set; }
    /// <summary>Texto del aviso de máximo de grupos.</summary>
    public string? AvisoProfesor { get; set; }
}

// ---------- Notas ----------

/// <summary>Una casilla de la planilla de notas, tal como llega del formulario.</summary>
public class NotaFormItem
{
    /// <summary>Matrícula (fila de la planilla).</summary>
    public int MatriculaId { get; set; }
    /// <summary>Materia (columna de la planilla).</summary>
    public int MateriaId { get; set; }
    /// <summary>Nota digitada (vacía = sin nota).</summary>
    public decimal? Nota { get; set; }
}

/// <summary>Pantalla de la planilla de notas de un grupo.</summary>
public class NotasViewModel
{
    /// <summary>Planilla con materias, estudiantes y notas.</summary>
    public PlanillaNotas Planilla { get; set; } = null!;
    /// <summary>Si las casillas se pueden editar o es solo de consulta.</summary>
    public bool PuedeEditar { get; set; }
}
