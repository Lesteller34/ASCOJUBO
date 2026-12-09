using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace Ascojubo.Web.Services.Certificaciones;

/// <summary>Datos que se imprimen en el certificado.</summary>
public sealed record DatosPdfCertificado(
    string Consecutivo,
    string CodigoVerificacion,
    string NombreEstudiante,
    string Cedula,
    string CodigoCurso,
    string NombreCurso,
    string Sede,
    string Periodo,
    decimal NotaFinal,
    IReadOnlyList<(string Materia, decimal Nota)> Materias,
    DateTime FechaEmision);

/// <summary>Genera el PDF de un certificado a partir de sus datos.</summary>
public interface IGeneradorPdfCertificado
{
    /// <summary>Devuelve el contenido del archivo PDF.</summary>
    byte[] Generar(DatosPdfCertificado datos);
}

/// <summary>
/// Genera el certificado en PDF con MigraDoc (PDFsharp-MigraDoc 6.2.4, licencia MIT).
/// Diseño: hoja carta horizontal, franja superior azul #1F6FB2 como el sistema, datos del
/// estudiante y del curso, tabla de materias con sus notas y línea de firma.
/// El logo de ASCOJUBO (wwwroot/img/logo-ascojubo.png) va en la esquina superior izquierda.
/// </summary>
public class GeneradorPdfCertificado : IGeneradorPdfCertificado
{
    // Azul institucional del sistema (#1F6FB2).
    private static readonly Color AzulAscojubo = new(0x1F, 0x6F, 0xB2);
    // Gris del texto, cultura de Costa Rica para fechas y números.
    private static readonly Color GrisTexto = new(0x55, 0x5B, 0x61);
    private static readonly CultureInfo CulturaCr = new("es-CR");

    // Ruta física del logo. Si el archivo no existe, el certificado se genera sin logo.
    private readonly string _rutaLogo;

    /// <summary>Calcula la ruta del logo dentro de wwwroot.</summary>
    /// <param name="entorno">Entorno web: da la carpeta wwwroot donde está el logo.</param>
    public GeneradorPdfCertificado(IWebHostEnvironment entorno)
    {
        _rutaLogo = Path.Combine(entorno.WebRootPath, "img", "logo-ascojubo.png");
    }

    /// <summary>Arma el certificado y lo devuelve como bytes de un archivo PDF.</summary>
    public byte[] Generar(DatosPdfCertificado datos)
    {
        var documento = new Document();
        documento.Info.Title = $"Certificado {datos.Consecutivo}";
        documento.Info.Author = "ASCOJUBO - Sistema de Gestión";

        // Fuente base del documento.
        var normal = documento.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 11;
        normal.Font.Color = GrisTexto;

        // Hoja carta horizontal (27,94 × 21,59 cm) con márgenes de 2 cm.
        var seccion = documento.AddSection();
        seccion.PageSetup.PageWidth = Unit.FromCentimeter(27.94);
        seccion.PageSetup.PageHeight = Unit.FromCentimeter(21.59);
        seccion.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
        seccion.PageSetup.BottomMargin = Unit.FromCentimeter(1.5);
        seccion.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        seccion.PageSetup.RightMargin = Unit.FromCentimeter(2);

        // ---- Logo en la esquina superior izquierda ----
        // Se posiciona respecto de la página y sin ajuste de texto, así que no empuja el
        // contenido hacia abajo: el certificado sigue cabiendo en una sola hoja.
        if (File.Exists(_rutaLogo))
        {
            var logo = seccion.AddImage(_rutaLogo);
            logo.LockAspectRatio = true;
            logo.Height = Unit.FromCentimeter(2.8);
            logo.RelativeHorizontal = RelativeHorizontal.Page;
            logo.RelativeVertical = RelativeVertical.Page;
            logo.Left = Unit.FromCentimeter(1.2);
            logo.Top = Unit.FromCentimeter(0.8);
            logo.WrapFormat.Style = WrapStyle.Through;
        }

        // ---- Franja superior azul con el nombre de la institución ----
        var encabezado = seccion.AddParagraph();
        encabezado.Format.Shading.Color = AzulAscojubo;
        encabezado.Format.Alignment = ParagraphAlignment.Center;
        encabezado.Format.SpaceAfter = Unit.FromCentimeter(0.2);
        encabezado.Format.LeftIndent = 0;
        var marca = encabezado.AddFormattedText("ASCOJUBO", TextFormat.Bold);
        marca.Font.Size = 22;
        marca.Font.Color = Colors.White;

        var institucion = seccion.AddParagraph(
            "Centro de Formación de la Asociación de Comercio Justo Bosque · Guácimo, Limón, Costa Rica");
        institucion.Format.Alignment = ParagraphAlignment.Center;
        institucion.Format.Font.Size = 10;
        institucion.Format.SpaceAfter = Unit.FromCentimeter(0.8);

        // ---- Título ----
        var titulo = seccion.AddParagraph("CERTIFICADO DE APROBACIÓN");
        titulo.Format.Alignment = ParagraphAlignment.Center;
        titulo.Format.Font.Size = 24;
        titulo.Format.Font.Bold = true;
        titulo.Format.Font.Color = AzulAscojubo;
        titulo.Format.SpaceAfter = Unit.FromCentimeter(0.6);

        // ---- Texto principal ----
        Centrado(seccion, "Se certifica que", 12, espacioDespues: 0.2);
        Centrado(seccion, datos.NombreEstudiante, 22, negrita: true, espacioDespues: 0.1);
        Centrado(seccion, $"cédula de identidad {datos.Cedula}", 11, espacioDespues: 0.4);
        Centrado(seccion, "aprobó satisfactoriamente el curso", 12, espacioDespues: 0.2);
        Centrado(seccion, $"{datos.NombreCurso} ({datos.CodigoCurso})", 18, negrita: true, espacioDespues: 0.2);
        Centrado(seccion,
            $"impartido en la {datos.Sede}, período {datos.Periodo}, con una nota final de {datos.NotaFinal.ToString("0.##", CulturaCr)}.",
            12, espacioDespues: 0.5);

        // ---- Tabla de materias aprobadas (muestra que no hay materias pendientes) ----
        if (datos.Materias.Count > 0)
        {
            var tabla = seccion.AddTable();
            tabla.Borders.Width = 0.5;
            tabla.Borders.Color = new Color(0xE2, 0xE5, 0xE8);
            tabla.Format.Font.Size = 9;
            tabla.Rows.LeftIndent = Unit.FromCentimeter(6.47);
            tabla.AddColumn(Unit.FromCentimeter(8));
            var columnaNota = tabla.AddColumn(Unit.FromCentimeter(3));
            columnaNota.Format.Alignment = ParagraphAlignment.Center;

            var cabecera = tabla.AddRow();
            cabecera.HeadingFormat = true;
            cabecera.Shading.Color = AzulAscojubo;
            cabecera.Format.Font.Bold = true;
            cabecera.Format.Font.Color = Colors.White;
            cabecera.Cells[0].AddParagraph("Materia");
            cabecera.Cells[1].AddParagraph("Nota");

            foreach (var (materia, nota) in datos.Materias)
            {
                var fila = tabla.AddRow();
                fila.Cells[0].AddParagraph(materia);
                fila.Cells[1].AddParagraph(nota.ToString("0.##", CulturaCr));
            }
        }

        // ---- Fecha, firma y datos de control ----
        var fecha = seccion.AddParagraph(
            $"Emitido en Guácimo, Limón, el {datos.FechaEmision.ToString("d 'de' MMMM 'de' yyyy", CulturaCr)}.");
        fecha.Format.Alignment = ParagraphAlignment.Center;
        fecha.Format.SpaceBefore = Unit.FromCentimeter(0.6);
        fecha.Format.SpaceAfter = Unit.FromCentimeter(1.3);

        var linea = seccion.AddParagraph("______________________________");
        linea.Format.Alignment = ParagraphAlignment.Center;
        Centrado(seccion, "Encargada del Programa", 10, negrita: true, espacioDespues: 0.4);

        var control = seccion.AddParagraph(
            $"Certificado N.º {datos.Consecutivo} · Código de verificación: {datos.CodigoVerificacion}");
        control.Format.Alignment = ParagraphAlignment.Center;
        control.Format.Font.Size = 8;

        // ---- Generar el PDF en memoria ----
        var renderizador = new PdfDocumentRenderer { Document = documento };
        renderizador.RenderDocument();
        using var flujo = new MemoryStream();
        renderizador.PdfDocument.Save(flujo, false);
        return flujo.ToArray();
    }

    /// <summary>Agrega un párrafo centrado con el tamaño y el espacio inferior indicados (en cm).</summary>
    private static void Centrado(Section seccion, string texto, double tamano, bool negrita = false, double espacioDespues = 0)
    {
        var parrafo = seccion.AddParagraph(texto);
        parrafo.Format.Alignment = ParagraphAlignment.Center;
        parrafo.Format.Font.Size = tamano;
        parrafo.Format.Font.Bold = negrita;
        parrafo.Format.SpaceAfter = Unit.FromCentimeter(espacioDespues);
    }
}
