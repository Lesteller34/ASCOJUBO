using System.ComponentModel.DataAnnotations;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.ViewModels.Academico;

/// <summary>Datos para el control de paginación.</summary>
public class PaginacionViewModel
{
    /// <summary>Página actual.</summary>
    public int NumeroPagina { get; set; }
    /// <summary>Cantidad total de páginas.</summary>
    public int TotalPaginas { get; set; }
    /// <summary>Cantidad total de registros.</summary>
    public int Total { get; set; }
    /// <summary>Filtros actuales, para conservarlos al cambiar de página.</summary>
    public Dictionary<string, string> Ruta { get; set; } = new();
}

// ---------- Estudiantes ----------

/// <summary>Pantalla Estudiantes: lista con filtros.</summary>
public class EstudiantesIndexViewModel
{
    /// <summary>Texto buscado en nombre o cédula.</summary>
    public string? Buscar { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }

    /// <summary>"activos" (predeterminado), "inactivos" o "todos".</summary>
    public string Estado { get; set; } = "activos";

    /// <summary>Página de resultados.</summary>
    public Pagina<EstudianteListaItem> Resultado { get; set; } = new(Array.Empty<EstudianteListaItem>(), 0, 1, Paginacion.TamanoPagina);
    /// <summary>Sedes para el filtro.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Muestra el botón «Nuevo estudiante» si tiene el permiso.</summary>
    public bool PuedeCrear { get; set; }
}

/// <summary>Formulario de registro o edición de estudiante (RF-001).</summary>
public class EstudianteFormViewModel
{
    /// <summary>Id del estudiante (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Cédula (se normaliza al guardar).</summary>
    [Required(ErrorMessage = "Ingrese la cédula.")]
    [StringLength(30, ErrorMessage = "Máximo 30 caracteres.")]
    [Display(Name = "Cédula")]
    public string Cedula { get; set; } = string.Empty;

    /// <summary>Nombre y apellidos.</summary>
    [Required(ErrorMessage = "Ingrese el nombre completo.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo de contacto (opcional).</summary>
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico (opcional)")]
    public string? Correo { get; set; }

    /// <summary>Teléfono de contacto (opcional).</summary>
    [StringLength(20, ErrorMessage = "Máximo 20 caracteres.")]
    [RegularExpression(@"^[0-9 +()\-]{8,20}$", ErrorMessage = "Ingrese un teléfono válido (al menos 8 dígitos).")]
    [Display(Name = "Teléfono (opcional)")]
    public string? Telefono { get; set; }

    /// <summary>Sede de origen (obligatoria).</summary>
    [Required(ErrorMessage = "Seleccione la sede.")]
    [Display(Name = "Sede")]
    public int? SedeId { get; set; }

    /// <summary>Consentimiento para el uso de datos personales (Ley 8968).</summary>
    [Display(Name = "El estudiante (o su encargado legal) autorizó el uso de sus datos personales para fines académicos y administrativos de ASCOJUBO (Ley 8968).")]
    public bool ConsentimientoDatos { get; set; }

    /// <summary>Sedes que el usuario puede modificar.</summary>
    public List<OpcionSede> SedesDisponibles { get; set; } = new();
}

/// <summary>Ficha del estudiante.</summary>
public class EstudianteDetalleViewModel
{
    /// <summary>Datos del estudiante.</summary>
    public EstudianteDetalle Detalle { get; set; } = null!;
    /// <summary>Matrículas del estudiante.</summary>
    public List<MatriculaEstudianteItem> Matriculas { get; set; } = new();
    /// <summary>Muestra el formulario de matrícula si tiene el permiso.</summary>
    public bool PuedeMatricular { get; set; }
    /// <summary>Grupos abiertos y con cupo donde se puede matricular.</summary>
    public List<SelectListItem> GruposDisponibles { get; set; } = new();
    /// <summary>Muestra «Editar» si tiene el permiso y la sede está en su alcance.</summary>
    public bool PuedeEditar { get; set; }
    /// <summary>Muestra «Dar de baja».</summary>
    public bool PuedeDarDeBaja { get; set; }
    /// <summary>Muestra «Reactivar».</summary>
    public bool PuedeReactivar { get; set; }
}

// ---------- Profesores ----------

/// <summary>Pantalla Profesores: lista con filtros.</summary>
public class ProfesoresIndexViewModel
{
    /// <summary>Texto buscado en nombre o cédula.</summary>
    public string? Buscar { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }
    /// <summary>Curso filtrado.</summary>
    public int? CursoId { get; set; }
    /// <summary>«activos» (predeterminado), «inactivos» o «todos».</summary>
    public string Estado { get; set; } = "activos";

    /// <summary>Página de resultados.</summary>
    public Pagina<ProfesorListaItem> Resultado { get; set; } = new(Array.Empty<ProfesorListaItem>(), 0, 1, Paginacion.TamanoPagina);
    /// <summary>Sedes para el filtro.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Cursos para el filtro.</summary>
    public List<OpcionCurso> Cursos { get; set; } = new();
    /// <summary>Muestra el botón «Nuevo profesor».</summary>
    public bool PuedeCrear { get; set; }
}

/// <summary>Formulario de registro o edición de profesor (RF-002).</summary>
public class ProfesorFormViewModel
{
    /// <summary>Id del profesor (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Cédula (se normaliza al guardar).</summary>
    [Required(ErrorMessage = "Ingrese la cédula.")]
    [StringLength(30, ErrorMessage = "Máximo 30 caracteres.")]
    [Display(Name = "Cédula")]
    public string Cedula { get; set; } = string.Empty;

    /// <summary>Nombre y apellidos.</summary>
    [Required(ErrorMessage = "Ingrese el nombre completo.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo de contacto (opcional).</summary>
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico (opcional)")]
    public string? Correo { get; set; }

    /// <summary>Teléfono de contacto (opcional).</summary>
    [StringLength(20, ErrorMessage = "Máximo 20 caracteres.")]
    [RegularExpression(@"^[0-9 +()\-]{8,20}$", ErrorMessage = "Ingrese un teléfono válido (al menos 8 dígitos).")]
    [Display(Name = "Teléfono (opcional)")]
    public string? Telefono { get; set; }

    /// <summary>Máximo de grupos por período antes de avisar (RF-005).</summary>
    [Range(1, ProfesorService.MaximoGruposPermitido, ErrorMessage = "Debe estar entre 1 y 20.")]
    [Display(Name = "Máximo de grupos por período")]
    public int MaxGrupos { get; set; } = 3;

    /// <summary>Sedes donde trabaja (al menos una).</summary>
    public List<int> SedeIds { get; set; } = new();
    /// <summary>Cursos que imparte (al menos uno).</summary>
    public List<int> CursoIds { get; set; } = new();

    /// <summary>Cuenta Docente vinculada (opcional).</summary>
    [Display(Name = "Cuenta de usuario Docente (opcional)")]
    public string? UsuarioId { get; set; }

    /// <summary>Sedes para las casillas.</summary>
    public List<OpcionSede> SedesDisponibles { get; set; } = new();
    /// <summary>Cursos para las casillas.</summary>
    public List<OpcionCurso> CursosDisponibles { get; set; } = new();
    /// <summary>Cuentas Docente sin vincular.</summary>
    public List<SelectListItem> CuentasDocentes { get; set; } = new();
}

/// <summary>Ficha del profesor.</summary>
public class ProfesorDetalleViewModel
{
    /// <summary>Datos del profesor.</summary>
    public ProfesorDetalle Detalle { get; set; } = null!;
    /// <summary>Grupos asignados al profesor.</summary>
    public List<GrupoListaItem> Grupos { get; set; } = new();
    /// <summary>Muestra «Editar».</summary>
    public bool PuedeEditar { get; set; }
    /// <summary>Muestra «Desactivar».</summary>
    public bool PuedeDesactivar { get; set; }
    /// <summary>Muestra «Activar».</summary>
    public bool PuedeActivar { get; set; }
}

// ---------- Cursos ----------

/// <summary>Pantalla Cursos: catálogo con filtros.</summary>
public class CursosIndexViewModel
{
    /// <summary>Texto buscado en código o nombre.</summary>
    public string? Buscar { get; set; }
    /// <summary>Tipo filtrado.</summary>
    public TipoCurso? Tipo { get; set; }
    /// <summary>«activos» (predeterminado), «inactivos» o «todos».</summary>
    public string Estado { get; set; } = "activos";
    /// <summary>Cursos encontrados.</summary>
    public List<CursoListaItem> Cursos { get; set; } = new();
    /// <summary>Muestra «Nuevo curso».</summary>
    public bool PuedeCrear { get; set; }
    /// <summary>Muestra «Editar».</summary>
    public bool PuedeEditar { get; set; }
    /// <summary>Muestra «Desactivar» o «Activar».</summary>
    public bool PuedeDesactivar { get; set; }
}

/// <summary>Formulario de curso.</summary>
public class CursoFormViewModel
{
    /// <summary>Id del curso (null al crear).</summary>
    public int? Id { get; set; }

    /// <summary>Código único del curso.</summary>
    [Required(ErrorMessage = "Ingrese el código.")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Entre 2 y 20 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    /// <summary>Nombre del curso.</summary>
    [Required(ErrorMessage = "Ingrese el nombre.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre del curso")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Técnico, idioma u otro.</summary>
    [Display(Name = "Tipo")]
    public TipoCurso Tipo { get; set; } = TipoCurso.Tecnico;

    /// <summary>Descripción opcional.</summary>
    [StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
    [Display(Name = "Descripción (opcional)")]
    public string? Descripcion { get; set; }

    /// <summary>Nota mínima de aprobación por materia (70 por defecto).</summary>
    [Range(typeof(decimal), "0", "100", ErrorMessage = "Debe estar entre 0 y 100.")]
    [Display(Name = "Nota mínima de aprobación")]
    public decimal NotaMinima { get; set; } = 70m;
}
