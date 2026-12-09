using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Authorization;

/// <summary>
/// Dirección de entrada de cada módulo para el menú y el panel.
/// Cada módulo nuevo se agrega aquí cuando se construye; mientras tanto aparece deshabilitado.
/// </summary>
public static class NavegacionModulos
{
    // Clave del módulo → controlador, acción y área (null = sin área) de su pantalla de entrada.
    private static readonly Dictionary<string, (string Controlador, string Accion, string? Area)> Rutas = new()
    {
        [Modulos.Administrador] = ("Usuarios", "Index", "Admin"),
        [Modulos.Estudiantes] = ("Estudiantes", "Index", null),
        [Modulos.Profesores] = ("Profesores", "Index", null),
        [Modulos.CursosGrupos] = ("Grupos", "Index", null),
        [Modulos.Certificaciones] = ("Certificaciones", "Solicitar", null),
        [Modulos.Reportes] = ("Reportes", "Index", null),
    };

    /// <summary>Devuelve la URL de entrada del módulo, o null si el módulo todavía no tiene pantalla.</summary>
    public static string? Ruta(IUrlHelper url, string claveModulo)
    {
        if (!Rutas.TryGetValue(claveModulo, out var r))
        {
            return null;
        }

        return url.Action(r.Accion, r.Controlador, new { area = r.Area ?? string.Empty });
    }
}
