using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.Services.Certificaciones;
using Ascojubo.Web.Services.Reportes;
using Ascojubo.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.ViewModels;

// ---------- Certificaciones (RF-007) ----------

/// <summary>Pantalla Certificaciones → Solicitar: búsqueda por cédula y expedientes del estudiante.</summary>
public class SolicitarCertificadoViewModel
{
    /// <summary>Cédula buscada (vacía = todavía no se ha buscado).</summary>
    public string? Cedula { get; set; }

    /// <summary>Estudiante encontrado (null si no se encontró o no se ha buscado).</summary>
    public EstudianteParaCertificar? Estudiante { get; set; }
    /// <summary>Expedientes de cada matrícula del estudiante.</summary>
    public List<ExpedienteMatricula> Expedientes { get; set; } = new();

    /// <summary>Tiene el permiso «Crear» del módulo Certificaciones.</summary>
    public bool PuedeEmitir { get; set; }

    /// <summary>Id del certificado recién emitido, para ofrecer la descarga.</summary>
    public int? CertificadoEmitidoId { get; set; }
}

/// <summary>Pantalla de historial de certificados emitidos, con filtros.</summary>
public class HistorialCertificadosViewModel
{
    /// <summary>Texto buscado (nombre, cédula o consecutivo).</summary>
    public string? Buscar { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }
    /// <summary>Curso filtrado.</summary>
    public int? CursoId { get; set; }
    /// <summary>Fecha inicial del rango.</summary>
    public DateTime? Desde { get; set; }
    /// <summary>Fecha final del rango.</summary>
    public DateTime? Hasta { get; set; }

    /// <summary>Página de resultados.</summary>
    public Pagina<CertificadoListaItem> Resultado { get; set; } = new(Array.Empty<CertificadoListaItem>(), 0, 1, Paginacion.TamanoPagina);
    /// <summary>Sedes para el filtro.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Cursos para el filtro.</summary>
    public List<OpcionCurso> Cursos { get; set; } = new();
}

// ---------- Reportes (RF-008) ----------

/// <summary>Pantalla de reportes consolidados entre sedes.</summary>
public class ReportesViewModel
{
    /// <summary>Sede filtrada (null = todas las visibles).</summary>
    public int? SedeId { get; set; }
    /// <summary>Curso filtrado.</summary>
    public int? CursoId { get; set; }
    /// <summary>Período filtrado.</summary>
    public int? PeriodoId { get; set; }

    /// <summary>Resultado del reporte.</summary>
    public ReporteConsolidado Reporte { get; set; } = new();
    /// <summary>Sedes para el filtro.</summary>
    public List<OpcionSede> Sedes { get; set; } = new();
    /// <summary>Cursos para el filtro.</summary>
    public List<OpcionCurso> Cursos { get; set; } = new();
    /// <summary>Períodos para el filtro.</summary>
    public List<SelectListItem> Periodos { get; set; } = new();

    /// <summary>Texto con los filtros aplicados, para el encabezado al imprimir.</summary>
    public string DescripcionFiltros { get; set; } = string.Empty;
}
