using Ascojubo.Web.Models.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ascojubo.Web.Data.Configuraciones;

/// <summary>Tabla de usuarios de Identity (AspNetUsers), ampliada con el nombre completo y las sedes.</summary>
public class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    /// <summary>Define el nombre y enlaza las relaciones con roles y sedes.</summary>
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.Property(u => u.NombreCompleto).IsRequired().HasMaxLength(150);

        // Se enlaza la relación usuario-rol que ya crea Identity con nuestras propiedades de navegación.
        b.HasMany(u => u.UsuarioRoles)
            .WithOne(ur => ur.Usuario)
            .HasForeignKey(ur => ur.UserId)
            .IsRequired();

        b.HasMany(u => u.UsuarioSedes)
            .WithOne(us => us.Usuario)
            .HasForeignKey(us => us.UsuarioId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Tabla de roles de Identity (AspNetRoles), ampliada con descripción, alcances y permisos.</summary>
public class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    /// <summary>Define las columnas propias y las relaciones con usuarios y permisos.</summary>
    public void Configure(EntityTypeBuilder<Rol> b)
    {
        b.Property(r => r.Descripcion).HasMaxLength(250);

        // Los alcances se guardan como texto para que la tabla sea legible.
        b.Property(r => r.AlcanceLectura).HasConversion<string>().HasMaxLength(20);
        b.Property(r => r.AlcanceEscritura).HasConversion<string>().HasMaxLength(20);

        b.HasMany(r => r.UsuarioRoles)
            .WithOne(ur => ur.Rol)
            .HasForeignKey(ur => ur.RoleId)
            .IsRequired();

        b.HasMany(r => r.Permisos)
            .WithOne(p => p.Rol)
            .HasForeignKey(p => p.RolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Tabla Sedes: nombre único.</summary>
public class SedeConfiguracion : IEntityTypeConfiguration<Sede>
{
    /// <summary>Define columnas e índices.</summary>
    public void Configure(EntityTypeBuilder<Sede> b)
    {
        b.ToTable("Sedes");
        b.Property(s => s.Nombre).IsRequired().HasMaxLength(100);
        b.Property(s => s.Ubicacion).HasMaxLength(200);
        b.HasIndex(s => s.Nombre).IsUnique();
    }
}

/// <summary>Tabla UsuarioSedes: sedes asignadas a cada usuario (llave compuesta).</summary>
public class UsuarioSedeConfiguracion : IEntityTypeConfiguration<UsuarioSede>
{
    /// <summary>Define la llave y la relación con la sede.</summary>
    public void Configure(EntityTypeBuilder<UsuarioSede> b)
    {
        b.ToTable("UsuarioSedes");
        b.HasKey(us => new { us.UsuarioId, us.SedeId });

        // Una sede con usuarios asignados no se puede borrar por accidente.
        b.HasOne(us => us.Sede)
            .WithMany(s => s.UsuarioSedes)
            .HasForeignKey(us => us.SedeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla Modulos: clave única que usa el código (por ejemplo «Estudiantes»).</summary>
public class ModuloConfiguracion : IEntityTypeConfiguration<Modulo>
{
    /// <summary>Define columnas e índices.</summary>
    public void Configure(EntityTypeBuilder<Modulo> b)
    {
        b.ToTable("Modulos");
        b.Property(m => m.Clave).IsRequired().HasMaxLength(50);
        b.Property(m => m.Nombre).IsRequired().HasMaxLength(100);
        b.HasIndex(m => m.Clave).IsUnique();
    }
}

/// <summary>Tabla PermisosRol: una fila por rol y módulo con sus cuatro acciones.</summary>
public class PermisoRolConfiguracion : IEntityTypeConfiguration<PermisoRol>
{
    /// <summary>Define la llave compuesta y la relación con el módulo.</summary>
    public void Configure(EntityTypeBuilder<PermisoRol> b)
    {
        b.ToTable("PermisosRol");
        b.HasKey(p => new { p.RolId, p.ModuloId });

        b.HasOne(p => p.Modulo)
            .WithMany()
            .HasForeignKey(p => p.ModuloId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Tabla BitacoraSeguridad: historial de cambios de seguridad (RF-003, RF-009).</summary>
public class BitacoraSeguridadConfiguracion : IEntityTypeConfiguration<BitacoraSeguridad>
{
    /// <summary>Define columnas, índices y relaciones.</summary>
    public void Configure(EntityTypeBuilder<BitacoraSeguridad> b)
    {
        b.ToTable("BitacoraSeguridad");
        b.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.ValorAnterior).HasMaxLength(500);
        b.Property(x => x.ValorNuevo).HasMaxLength(500);
        b.Property(x => x.Detalle).HasMaxLength(1000);
        b.HasIndex(x => x.Fecha);

        // Restrict en ambas: SQL Server no admite dos rutas de borrado en cascada hacia la misma tabla,
        // y la bitácora no debe perderse.
        b.HasOne(x => x.UsuarioAfectado)
            .WithMany()
            .HasForeignKey(x => x.UsuarioAfectadoId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.RealizadoPor)
            .WithMany()
            .HasForeignKey(x => x.RealizadoPorId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
