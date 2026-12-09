using System.ComponentModel.DataAnnotations;

namespace Ascojubo.Web.Models.Enums;

/// <summary>Resultado de una solicitud de certificación.</summary>
public enum ResultadoSolicitud
{
    /// <summary>Se emitió el certificado (o ya existía).</summary>
    [Display(Name = "Emitido")]
    Emitido,

    /// <summary>Se rechazó porque el expediente estaba incompleto.</summary>
    [Display(Name = "Rechazado")]
    Rechazado
}
