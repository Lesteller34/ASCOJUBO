using Ascojubo.Web.Models.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Ascojubo.Web.Data;

/// <summary>
/// Contexto de EF Core (Code First). Hereda de IdentityDbContext para incluir las tablas
/// de usuarios y roles, con la relación usuario-rol ampliada (UsuarioRol).
/// </summary>
public class AppDbContext : IdentityDbContext<
    Usuario,
    Rol,
    string,
    IdentityUserClaim<string>,
    UsuarioRol,
    IdentityUserLogin<string>,
    IdentityRoleClaim<string>,
    IdentityUserToken<string>>
{
    /// <summary>Recibe la cadena de conexión y el proveedor (SQL Server) configurados en Program.cs.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Seguridad: sedes, asignación usuario-sede, módulos, permisos por rol y bitácora.
    /// <summary>Sedes del centro (son datos: agregar una no cambia la estructura).</summary>
    public DbSet<Sede> Sedes => Set<Sede>();
    /// <summary>Sedes asignadas a cada usuario.</summary>
    public DbSet<UsuarioSede> UsuarioSedes => Set<UsuarioSede>();
    /// <summary>Módulos del sistema (menú y matriz de permisos).</summary>
    public DbSet<Modulo> Modulos => Set<Modulo>();
    /// <summary>Permisos de cada rol por módulo (consultar, crear, editar, eliminar).</summary>
    public DbSet<PermisoRol> PermisosRol => Set<PermisoRol>();
    /// <summary>Registro de cambios de rol, sede, contraseña y estado de usuarios.</summary>
    public DbSet<BitacoraSeguridad> BitacoraSeguridad => Set<BitacoraSeguridad>();

    // Académico
    /// <summary>Estudiantes (RF-001).</summary>
    public DbSet<Estudiante> Estudiantes => Set<Estudiante>();
    /// <summary>Catálogo de cursos (RF-004).</summary>
    public DbSet<Curso> Cursos => Set<Curso>();
    /// <summary>Profesores (RF-002).</summary>
    public DbSet<Profesor> Profesores => Set<Profesor>();
    /// <summary>Sedes donde trabaja cada profesor.</summary>
    public DbSet<ProfesorSede> ProfesorSedes => Set<ProfesorSede>();
    /// <summary>Cursos que puede impartir cada profesor.</summary>
    public DbSet<ProfesorCurso> ProfesorCursos => Set<ProfesorCurso>();
    /// <summary>Materias de cada curso (columnas de la planilla de notas).</summary>
    public DbSet<Materia> Materias => Set<Materia>();
    /// <summary>Cursos que son requisito previo de otro curso.</summary>
    public DbSet<CursoRequisito> CursoRequisitos => Set<CursoRequisito>();
    /// <summary>Períodos lectivos (fechas de inicio y fin).</summary>
    public DbSet<Periodo> Periodos => Set<Periodo>();
    /// <summary>Grupos: un curso en una sede y un período, con cupo.</summary>
    public DbSet<Grupo> Grupos => Set<Grupo>();
    /// <summary>Horarios semanales de cada grupo.</summary>
    public DbSet<HorarioGrupo> HorariosGrupo => Set<HorarioGrupo>();
    /// <summary>Matrículas de estudiantes en grupos (RF-006).</summary>
    public DbSet<Matricula> Matriculas => Set<Matricula>();
    /// <summary>Notas por materia de cada matrícula.</summary>
    public DbSet<Calificacion> Calificaciones => Set<Calificacion>();

    // Certificaciones
    /// <summary>Certificados emitidos (RF-007).</summary>
    public DbSet<Certificado> Certificados => Set<Certificado>();
    /// <summary>Todas las solicitudes de certificación, emitidas o rechazadas (indicador del plan de pruebas).</summary>
    public DbSet<SolicitudCertificacion> SolicitudesCertificacion => Set<SolicitudCertificacion>();

    /// <summary>Aplica la configuración de Identity y luego todas las clases IEntityTypeConfiguration del proyecto.</summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero la configuración de Identity; después la nuestra, que la amplía.
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
