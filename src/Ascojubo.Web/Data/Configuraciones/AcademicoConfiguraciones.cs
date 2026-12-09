using Ascojubo.Web.Models.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ascojubo.Web.Data.Configuraciones;

/// <summary>Tabla Estudiantes: cédula única, longitudes de texto e índices de búsqueda.</summary>
public class EstudianteConfiguracion : IEntityTypeConfiguration<Estudiante>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<Estudiante> b)
    {
        b.ToTable("Estudiantes");
        b.Property(e => e.Cedula).IsRequired().HasMaxLength(20);
        b.Property(e => e.NombreCompleto).IsRequired().HasMaxLength(150);
        b.Property(e => e.Correo).HasMaxLength(256);
        b.Property(e => e.Telefono).HasMaxLength(20);
        b.Property(e => e.MotivoBaja).HasMaxLength(250);

        // RF-001: la cédula no se puede duplicar (también lo garantiza la base de datos).
        b.HasIndex(e => e.Cedula).IsUnique();
        b.HasIndex(e => new { e.SedeId, e.Activo });
        b.HasIndex(e => e.NombreCompleto);

        b.HasOne(e => e.Sede).WithMany().HasForeignKey(e => e.SedeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.RegistradoPor).WithMany().HasForeignKey(e => e.RegistradoPorId)
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.BajaPor).WithMany().HasForeignKey(e => e.BajaPorId)
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla Cursos: código único; el tipo se guarda como texto y la nota mínima con dos decimales.</summary>
public class CursoConfiguracion : IEntityTypeConfiguration<Curso>
{
    /// <summary>Define columnas e índices.</summary>
    public void Configure(EntityTypeBuilder<Curso> b)
    {
        b.ToTable("Cursos");
        b.Property(c => c.Codigo).IsRequired().HasMaxLength(20);
        b.Property(c => c.Nombre).IsRequired().HasMaxLength(150);
        b.Property(c => c.Tipo).HasConversion<string>().HasMaxLength(20);
        b.Property(c => c.Descripcion).HasMaxLength(500);
        b.Property(c => c.NotaMinima).HasPrecision(5, 2);
        b.HasIndex(c => c.Codigo).IsUnique();
    }
}

/// <summary>Tabla Profesores: cédula única y vínculo opcional con una cuenta de usuario (Docente).</summary>
public class ProfesorConfiguracion : IEntityTypeConfiguration<Profesor>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<Profesor> b)
    {
        b.ToTable("Profesores");
        b.Property(p => p.Cedula).IsRequired().HasMaxLength(20);
        b.Property(p => p.NombreCompleto).IsRequired().HasMaxLength(150);
        b.Property(p => p.Correo).HasMaxLength(256);
        b.Property(p => p.Telefono).HasMaxLength(20);
        b.HasIndex(p => p.Cedula).IsUnique();

        // Una cuenta de usuario se vincula con un solo profesor.
        b.HasIndex(p => p.UsuarioId).IsUnique().HasFilter("[UsuarioId] IS NOT NULL");
        b.HasOne(p => p.Usuario).WithMany().HasForeignKey(p => p.UsuarioId)
            .IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla ProfesorSedes: sedes donde trabaja cada profesor (llave compuesta).</summary>
public class ProfesorSedeConfiguracion : IEntityTypeConfiguration<ProfesorSede>
{
    /// <summary>Define la llave y las relaciones.</summary>
    public void Configure(EntityTypeBuilder<ProfesorSede> b)
    {
        b.ToTable("ProfesorSedes");
        b.HasKey(x => new { x.ProfesorId, x.SedeId });
        b.HasOne(x => x.Profesor).WithMany(p => p.Sedes).HasForeignKey(x => x.ProfesorId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla ProfesorCursos: cursos que puede impartir cada profesor (llave compuesta).</summary>
public class ProfesorCursoConfiguracion : IEntityTypeConfiguration<ProfesorCurso>
{
    /// <summary>Define la llave y las relaciones.</summary>
    public void Configure(EntityTypeBuilder<ProfesorCurso> b)
    {
        b.ToTable("ProfesorCursos");
        b.HasKey(x => new { x.ProfesorId, x.CursoId });
        b.HasOne(x => x.Profesor).WithMany(p => p.Cursos).HasForeignKey(x => x.ProfesorId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Curso).WithMany(c => c.ProfesorCursos).HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Restrict);
    }
}
