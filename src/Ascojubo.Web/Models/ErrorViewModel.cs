namespace Ascojubo.Web.Models;

/// <summary>Datos de la pantalla de error genérica (plantilla de ASP.NET Core).</summary>
public class ErrorViewModel
{
    /// <summary>Identificador de la solicitud que falló, para buscarla en los registros.</summary>
    public string? RequestId { get; set; }

    /// <summary>Muestra el identificador solo si existe.</summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
