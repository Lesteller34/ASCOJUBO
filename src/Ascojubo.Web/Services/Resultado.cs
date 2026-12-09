namespace Ascojubo.Web.Services;

/// <summary>Resultado de una operación de negocio: éxito o la lista de motivos por los que no se hizo.</summary>
public sealed class Resultado
{
    /// <summary>Motivos por los que la operación no se hizo (vacío si salió bien).</summary>
    public List<string> Errores { get; } = new();

    /// <summary>Verdadero cuando no hay errores.</summary>
    public bool Exito => Errores.Count == 0;

    /// <summary>Crea un resultado exitoso.</summary>
    public static Resultado Ok() => new();

    /// <summary>Crea un resultado fallido con uno o varios mensajes para mostrar al usuario.</summary>
    public static Resultado Error(params string[] errores)
    {
        var resultado = new Resultado();
        resultado.Errores.AddRange(errores);
        return resultado;
    }
}
