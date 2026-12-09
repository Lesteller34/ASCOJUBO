using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.Models.Enums;

/// <summary>Tipo de curso (RF-004: cursos técnicos, de idiomas u otros).</summary>
public enum TipoCurso
{
    /// <summary>Curso técnico.</summary>
    [Display(Name = "Técnico")]
    Tecnico,

    /// <summary>Curso de idioma.</summary>
    [Display(Name = "Idioma")]
    Idioma,

    /// <summary>Cualquier otro tipo de curso.</summary>
    [Display(Name = "Otro")]
    Otro
}
