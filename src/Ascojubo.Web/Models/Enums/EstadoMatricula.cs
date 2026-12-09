using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.Models.Enums;

/// <summary>Estado de una matrícula. Solo las activas ocupan cupo.</summary>
public enum EstadoMatricula
{
    /// <summary>Cursando: ocupa cupo y puede recibir notas.</summary>
    [Display(Name = "Activa")]
    Activa,

    /// <summary>Se retiró del grupo: libera el cupo y no se puede certificar.</summary>
    [Display(Name = "Retirada")]
    Retirada
}
