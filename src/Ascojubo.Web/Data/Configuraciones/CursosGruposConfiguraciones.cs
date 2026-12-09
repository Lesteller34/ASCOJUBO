using Ascojubo.Web.Models.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ascojubo.Web.Data.Configuraciones;

/// <summary>Tabla Materias: nombre obligatorio y sin repetir dentro del mismo curso.</summary>
public class MateriaConfiguracion : IEntityTypeConfiguration<Materia>
{
    /// <summary>Define columnas, índices y relaciones (Fluent API de EF Core).</summary>
    public void Configure(EntityTypeBuilder<Materia> b)
    {
        b.ToTable("Materias");
        b.Property(m => m.Nombre).IsRequired().HasMaxLength(150);
        b.HasIndex(m => new { m.CursoId, m.Nombre }).IsUnique();
        b.HasOne(m => m.Curso).WithMany(c => c.Materias).HasForeignKey(m => m.CursoId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Tabla CursoRequisitos: qué curso hay que aprobar antes de matricular otro.</summary>
public class CursoRequisitoConfiguracion : IEntityTypeConfiguration<CursoRequisito>
{
    /// <summary>Llave compuesta (curso, requisito); borrar un curso no borra los cursos que eran su requisito.</summary>
    public void Configure(EntityTypeBuilder<CursoRequisito> b)
    {
        b.ToTable("CursoRequisitos");
        b.HasKey(r => new { r.CursoId, r.RequisitoCursoId });
        b.HasOne(r => r.Curso).WithMany(c => c.Requisitos).HasForeignKey(r => r.CursoId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Requisito).WithMany().HasForeignKey(r => r.RequisitoCursoId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla Periodos: nombre único (por ejemplo «I-2027»).</summary>
public class PeriodoConfiguracion : IEntityTypeConfiguration<Periodo>
{
    /// <summary>Define columnas e índices.</summary>
    public void Configure(EntityTypeBuilder<Periodo> b)
    {
        b.ToTable("Periodos");
        b.Property(p => p.Nombre).IsRequired().HasMaxLength(50);
        b.HasIndex(p => p.Nombre).IsUnique();
    }
}

/// <summary>Tabla Grupos: código único por período e índice por sede y período para los filtros.</summary>
public class GrupoConfiguracion : IEntityTypeConfiguration<Grupo>
{
    /// <summary>Define columnas, índices y relaciones; Restrict evita borrar cursos, sedes o períodos que tienen grupos.</summary>
    public void Configure(EntityTypeBuilder<Grupo> b)
    {
        b.ToTable("Grupos");
        b.Property(g => g.Codigo).IsRequired().HasMaxLength(30);
        b.HasIndex(g => new { g.PeriodoId, g.Codigo }).IsUnique();
        b.HasIndex(g => new { g.SedeId, g.PeriodoId });

        // RF-004: no hay grupo sin curso, sede y período.
        b.HasOne(g => g.Curso).WithMany().HasForeignKey(g => g.CursoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(g => g.Sede).WithMany().HasForeignKey(g => g.SedeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(g => g.Periodo).WithMany().HasForeignKey(g => g.PeriodoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(g => g.Profesor).WithMany().HasForeignKey(g => g.ProfesorId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla HorariosGrupo: los horarios se borran junto con su grupo.</summary>
public class HorarioGrupoConfiguracion : IEntityTypeConfiguration<HorarioGrupo>
{
    /// <summary>Define la relación con el grupo.</summary>
    public void Configure(EntityTypeBuilder<HorarioGrupo> b)
    {
        b.ToTable("HorariosGrupo");
        b.HasOne(h => h.Grupo).WithMany(g => g.Horarios).HasForeignKey(h => h.GrupoId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Tabla Matriculas: un estudiante a lo sumo una vez por grupo; el estado se guarda como texto.</summary>
public class MatriculaConfiguracion : IEntityTypeConfiguration<Matricula>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<Matricula> b)
    {
        b.ToTable("Matriculas");
        b.Property(m => m.Estado).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(m => new { m.EstudianteId, m.GrupoId }).IsUnique();
        b.HasIndex(m => new { m.GrupoId, m.Estado });

        b.HasOne(m => m.Estudiante).WithMany().HasForeignKey(m => m.EstudianteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Grupo).WithMany(g => g.Matriculas).HasForeignKey(m => m.GrupoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.RegistradaPor).WithMany().HasForeignKey(m => m.RegistradaPorId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.RetiradaPor).WithMany().HasForeignKey(m => m.RetiradaPorId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla Calificaciones: una nota por materia y matrícula, con dos decimales.</summary>
public class CalificacionConfiguracion : IEntityTypeConfiguration<Calificacion>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<Calificacion> b)
    {
        b.ToTable("Calificaciones");
        b.Property(c => c.Nota).HasPrecision(5, 2);
        b.HasIndex(c => new { c.MatriculaId, c.MateriaId }).IsUnique();

        b.HasOne(c => c.Matricula).WithMany(m => m.Calificaciones).HasForeignKey(c => c.MatriculaId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(c => c.Materia).WithMany().HasForeignKey(c => c.MateriaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(c => c.RegistradaPor).WithMany().HasForeignKey(c => c.RegistradaPorId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}
