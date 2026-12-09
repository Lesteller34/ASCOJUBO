using System.Linq.Expressions;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;

namespace Ascojubo.Web.Services.Academico;

/// <summary>
/// Reglas académicas compartidas por matrícula, requisitos previos y certificaciones.
/// Están en un solo lugar para que todos los módulos apliquen exactamente el mismo criterio.
/// </summary>
public static class ReglasAcademicas
{
    /// <summary>
    /// Una matrícula está APROBADA cuando:
    /// 1) no fue retirada,
    /// 2) el curso tiene al menos una materia, y
    /// 3) todas las materias del curso tienen una nota mayor o igual que la nota mínima del curso.
    /// Se escribe como expresión para que EF Core la traduzca a SQL (se evalúa en la base de datos).
    /// </summary>
    public static readonly Expression<Func<Matricula, bool>> Aprobada = m =>
        m.Estado != EstadoMatricula.Retirada
        && m.Grupo.Curso.Materias.Any()
        && m.Grupo.Curso.Materias.All(materia =>
            m.Calificaciones.Any(c => c.MateriaId == materia.Id && c.Nota >= m.Grupo.Curso.NotaMinima));

    /// <summary>Dos bloques de horario chocan si son el mismo día y sus horas se cruzan.</summary>
    public static bool Chocan(HorarioDato a, HorarioDato b) =>
        a.Dia == b.Dia && a.Inicio < b.Fin && b.Inicio < a.Fin;

    /// <summary>Dos períodos se traslapan si alguno empieza antes de que termine el otro.</summary>
    public static bool PeriodosSeTraslapan(DateOnly inicioA, DateOnly finA, DateOnly inicioB, DateOnly finB) =>
        inicioA <= finB && inicioB <= finA;

    /// <summary>Nombre del día en español.</summary>
    public static string NombreDia(DayOfWeek dia) => dia switch
    {
        DayOfWeek.Monday => "Lunes",
        DayOfWeek.Tuesday => "Martes",
        DayOfWeek.Wednesday => "Miércoles",
        DayOfWeek.Thursday => "Jueves",
        DayOfWeek.Friday => "Viernes",
        DayOfWeek.Saturday => "Sábado",
        _ => "Domingo"
    };

    /// <summary>Días en el orden de una semana de clases (lunes primero).</summary>
    public static readonly DayOfWeek[] DiasSemana =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    /// <summary>Texto corto de un horario, por ejemplo «Lunes 18:00-20:00; Miércoles 18:00-20:00».</summary>
    public static string TextoHorario(IEnumerable<HorarioDato> horarios) =>
        string.Join("; ", horarios
            .OrderBy(h => ((int)h.Dia + 6) % 7)   // lunes = 0 … domingo = 6
            .ThenBy(h => h.Inicio)
            .Select(h => $"{NombreDia(h.Dia)} {h.Inicio:HH\\:mm}-{h.Fin:HH\\:mm}"));
}

/// <summary>Un bloque de horario sin depender de la entidad (para validar antes de guardar).</summary>
public sealed record HorarioDato(DayOfWeek Dia, TimeOnly Inicio, TimeOnly Fin);
