using Ascojubo.Web.Models.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ascojubo.Web.Data.Configuraciones;

/// <summary>Tabla Certificados: copia de los datos impresos, un certificado por matrícula y consecutivo único.</summary>
public class CertificadoConfiguracion : IEntityTypeConfiguration<Certificado>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<Certificado> b)
    {
        b.ToTable("Certificados");
        b.Property(c => c.Consecutivo).IsRequired().HasMaxLength(60);
        b.Property(c => c.CodigoVerificacion).IsRequired().HasMaxLength(20);
        b.Property(c => c.NombreEstudiante).IsRequired().HasMaxLength(150);
        b.Property(c => c.Cedula).IsRequired().HasMaxLength(20);
        b.Property(c => c.CodigoCurso).IsRequired().HasMaxLength(20);
        b.Property(c => c.NombreCurso).IsRequired().HasMaxLength(150);
        b.Property(c => c.Sede).IsRequired().HasMaxLength(100);
        b.Property(c => c.Periodo).IsRequired().HasMaxLength(50);
        b.Property(c => c.NotaFinal).HasPrecision(5, 2);

        // Un certificado por matrícula y un número único (también lo garantiza la base de datos).
        b.HasIndex(c => c.MatriculaId).IsUnique();
        b.HasIndex(c => c.Consecutivo).IsUnique();
        b.HasIndex(c => c.FechaEmision);
        b.HasIndex(c => new { c.SedeId, c.CursoId, c.PeriodoId });

        b.HasOne(c => c.Matricula).WithMany().HasForeignKey(c => c.MatriculaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(c => c.EmitidoPor).WithMany().HasForeignKey(c => c.EmitidoPorId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla SolicitudesCertificacion: cada intento de emitir, con su resultado y motivo.</summary>
public class SolicitudCertificacionConfiguracion : IEntityTypeConfiguration<SolicitudCertificacion>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<SolicitudCertificacion> b)
    {
        b.ToTable("SolicitudesCertificacion");
        b.Property(s => s.Resultado).HasConversion<string>().HasMaxLength(20);
        b.Property(s => s.Motivo).HasMaxLength(1000);
        b.HasIndex(s => s.Fecha);
        b.HasIndex(s => new { s.SedeId, s.CursoId, s.PeriodoId });

        b.HasOne(s => s.Matricula).WithMany().HasForeignKey(s => s.MatriculaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.Usuario).WithMany().HasForeignKey(s => s.UsuarioId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
    }
}
