namespace Ascojubo.Web.Authorization;

/// <summary>Claves de los módulos. Deben coincidir con la tabla Modulos.</summary>
public static class Modulos
{
    /// <summary>Registro y matrícula de estudiantes (RF-001).</summary>
    public const string Estudiantes = "Estudiantes";
    /// <summary>Registro de profesores (RF-002).</summary>
    public const string Profesores = "Profesores";
    /// <summary>Cursos, grupos, asignación de profesores, matrícula y notas (RF-004 a RF-006).</summary>
    public const string CursosGrupos = "CursosGrupos";
    /// <summary>Emisión y consulta de certificados (RF-007).</summary>
    public const string Certificaciones = "Certificaciones";
    /// <summary>Reportes consolidados entre sedes (RF-008).</summary>
    public const string Reportes = "Reportes";
    /// <summary>Usuarios, roles, permisos y bitácora (RF-003, RF-009). Solo para el rol del sistema.</summary>
    public const string Administrador = "Administrador";

    /// <summary>Catálogo usado por los datos semilla: clave, nombre visible y orden.</summary>
    public static readonly IReadOnlyList<(string Clave, string Nombre, int Orden)> Catalogo = new[]
    {
        (Estudiantes, "Estudiantes", 1),
        (Profesores, "Profesores", 2),
        (CursosGrupos, "Cursos y grupos", 3),
        (Certificaciones, "Certificaciones", 4),
        (Reportes, "Reportes", 5),
        (Administrador, "Administrador", 6)
    };
}

/// <summary>Nombres de los cuatro roles iniciales.</summary>
public static class RolesSistema
{
    /// <summary>Encargada del Programa: acceso total, incluido el módulo Administrador.</summary>
    public const string Administradora = "Administradora del sistema";
    /// <summary>Asistente de la sede principal: trabaja en las tres sedes.</summary>
    public const string Asistente = "Asistente Administrativa";
    /// <summary>Encargado de una sede adicional: consulta las tres sedes y modifica solo la suya.</summary>
    public const string AdministradorSede = "Administrador de Sede";
    /// <summary>Profesor con cuenta: solo consulta sus grupos asignados.</summary>
    public const string Docente = "Docente";
}

/// <summary>Claims propios que se agregan a la sesión del usuario.</summary>
public static class ClaimsAscojubo
{
    /// <summary>Nombre completo del usuario, para mostrarlo en el menú.</summary>
    public const string NombreCompleto = "ascojubo:nombre";
    /// <summary>«true» mientras el usuario tenga una contraseña temporal sin cambiar (RF-009).</summary>
    public const string DebeCambiarContrasena = "ascojubo:debe_cambiar";
}
