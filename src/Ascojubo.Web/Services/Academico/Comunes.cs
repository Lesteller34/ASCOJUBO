using System.Text.RegularExpressions;

namespace Ascojubo.Web.Services.Academico;

/// <summary>Una página de resultados (las listas se paginan para responder en menos de 3 segundos, RNF-004).</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int TamanoPagina)
{
    /// <summary>Cantidad de páginas (al menos 1, aunque no haya resultados).</summary>
    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(Total / (double)TamanoPagina));
}

/// <summary>Reglas comunes de paginación de las listas.</summary>
public static class Paginacion
{
    /// <summary>Filas por página en todas las listas.</summary>
    public const int TamanoPagina = 20;

    /// <summary>Corrige números de página inválidos (0 o negativos) a la página 1.</summary>
    public static int Normalizar(int pagina) => pagina < 1 ? 1 : pagina;
}

/// <summary>
/// Normaliza cédulas: mayúsculas, sin guiones ni espacios. Así «1-0234-0567» y «102340567»
/// se reconocen como la misma cédula. Acepta cédulas nacionales, DIMEX y pasaportes.
/// </summary>
public static partial class Cedulas
{
    /// <summary>Largo mínimo aceptado (después de normalizar).</summary>
    public const int LongitudMinima = 5;
    /// <summary>Largo máximo aceptado (igual al de la columna en la base de datos).</summary>
    public const int LongitudMaxima = 20;

    /// <summary>Quita todo lo que no sea letra o número y pasa a mayúsculas.</summary>
    public static string Normalizar(string? cedula) =>
        NoAlfanumerico().Replace((cedula ?? string.Empty).ToUpperInvariant(), string.Empty);

    /// <summary>Devuelve el mensaje de error si la cédula no tiene un largo válido, o null si está bien.</summary>
    public static string? Validar(string cedulaNormalizada) =>
        cedulaNormalizada.Length is < LongitudMinima or > LongitudMaxima
            ? $"La cédula debe tener entre {LongitudMinima} y {LongitudMaxima} letras o números."
            : null;

    /// <summary>Expresión regular generada en compilación: cualquier carácter que no sea A-Z o 0-9.</summary>
    [GeneratedRegex("[^A-Z0-9]")]
    private static partial Regex NoAlfanumerico();
}
