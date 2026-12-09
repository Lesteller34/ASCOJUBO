using System.ComponentModel.DataAnnotations;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services.Admin;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Ascojubo.Web.ViewModels.Admin;

/// <summary>Sede para listas y casillas de selección.</summary>
public class OpcionSede
{
    /// <summary>Id de la sede.</summary>
    public int Id { get; set; }
    /// <summary>Nombre de la sede.</summary>
    public string Nombre { get; set; } = string.Empty;
}

// ---------- Usuarios ----------

/// <summary>Filtros de la lista de usuarios.</summary>
public class FiltroUsuariosViewModel
{
    /// <summary>Texto buscado en nombre o correo.</summary>
    public string? Buscar { get; set; }
    /// <summary>Rol filtrado.</summary>
    public string? RolId { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }

    /// <summary>"activos", "inactivos" o vacío (todos).</summary>
    public string? Estado { get; set; }
}

/// <summary>Pantalla Administrador → Usuarios.</summary>
public class UsuariosIndexViewModel
{
    /// <summary>Filtros aplicados.</summary>
    public FiltroUsuariosViewModel Filtro { get; set; } = new();
    /// <summary>Usuarios encontrados.</summary>
    public List<UsuarioListaItem> Usuarios { get; set; } = new();
    /// <summary>Roles para el filtro.</summary>
    public List<SelectListItem> Roles { get; set; } = new();
    /// <summary>Sedes para el filtro.</summary>
    public List<SelectListItem> Sedes { get; set; } = new();
}

/// <summary>Formulario de usuario nuevo (RF-003).</summary>
public class UsuarioNuevoViewModel
{
    /// <summary>Nombre y apellidos.</summary>
    [Required(ErrorMessage = "Ingrese el nombre completo.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo electrónico; también es el usuario para iniciar sesión.</summary>
    [Required(ErrorMessage = "Ingrese el correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico (será el usuario)")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Rol asignado (exactamente uno).</summary>
    [Required(ErrorMessage = "Seleccione un rol.")]
    [Display(Name = "Rol")]
    public string RolId { get; set; } = string.Empty;

    /// <summary>Sedes asignadas (al menos una; exactamente una si el rol lo exige).</summary>
    [Display(Name = "Sede(s)")]
    public List<int> SedeIds { get; set; } = new();

    /// <summary>Contraseña temporal que el usuario deberá cambiar al entrar.</summary>
    [Required(ErrorMessage = "Ingrese la contraseña temporal.")]
    [StringLength(100, MinimumLength = ReglasContrasena.LongitudMinima, ErrorMessage = ReglasContrasena.MensajeLongitud)]
    [RegularExpression(ReglasContrasena.Patron, ErrorMessage = ReglasContrasena.MensajePatron)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña temporal")]
    public string ContrasenaTemporal { get; set; } = string.Empty;

    /// <summary>Repetición de la contraseña temporal.</summary>
    [Required(ErrorMessage = "Confirme la contraseña temporal.")]
    [Compare(nameof(ContrasenaTemporal), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña temporal")]
    public string ConfirmarContrasena { get; set; } = string.Empty;

    /// <summary>Roles para la lista desplegable.</summary>
    public List<SelectListItem> Roles { get; set; } = new();
    /// <summary>Sedes para las casillas.</summary>
    public List<OpcionSede> SedesDisponibles { get; set; } = new();
    /// <summary>Roles que exigen una sola sede (se muestran como aviso junto a las casillas).</summary>
    public List<string> RolesSedeUnica { get; set; } = new();
}

/// <summary>Formulario para editar nombre y correo de un usuario.</summary>
public class UsuarioEditarViewModel
{
    /// <summary>Id del usuario.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Nombre y apellidos.</summary>
    [Required(ErrorMessage = "Ingrese el nombre completo.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    /// <summary>Correo electrónico (usuario de ingreso).</summary>
    [Required(ErrorMessage = "Ingrese el correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256)]
    [Display(Name = "Correo electrónico (usuario)")]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Ficha del usuario que se muestra al lado del formulario.</summary>
    public UsuarioDetalle? Detalle { get; set; }
}

/// <summary>Formulario para cambiar el rol y las sedes de un usuario.</summary>
public class AsignarRolSedeViewModel
{
    /// <summary>Usuario elegido.</summary>
    public string? UsuarioId { get; set; }

    /// <summary>Rol nuevo.</summary>
    [Required(ErrorMessage = "Seleccione un rol.")]
    [Display(Name = "Rol")]
    public string RolId { get; set; } = string.Empty;

    /// <summary>Sedes nuevas.</summary>
    [Display(Name = "Sede(s)")]
    public List<int> SedeIds { get; set; } = new();

    /// <summary>Ficha del usuario elegido.</summary>
    public UsuarioDetalle? Detalle { get; set; }
    /// <summary>Usuarios para la lista desplegable.</summary>
    public List<SelectListItem> Usuarios { get; set; } = new();
    /// <summary>Roles para la lista desplegable.</summary>
    public List<SelectListItem> Roles { get; set; } = new();
    /// <summary>Sedes para las casillas.</summary>
    public List<OpcionSede> SedesDisponibles { get; set; } = new();
    /// <summary>Roles que exigen una sola sede.</summary>
    public List<string> RolesSedeUnica { get; set; } = new();
}

/// <summary>Formulario para asignar una contraseña temporal (RF-009).</summary>
public class RestablecerViewModel
{
    /// <summary>Usuario al que se le restablece la contraseña.</summary>
    [Required(ErrorMessage = "Seleccione un usuario.")]
    public string UsuarioId { get; set; } = string.Empty;

    /// <summary>Contraseña temporal de un solo uso.</summary>
    [Required(ErrorMessage = "Ingrese la contraseña temporal.")]
    [StringLength(100, MinimumLength = ReglasContrasena.LongitudMinima, ErrorMessage = ReglasContrasena.MensajeLongitud)]
    [RegularExpression(ReglasContrasena.Patron, ErrorMessage = ReglasContrasena.MensajePatron)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña temporal")]
    public string ContrasenaTemporal { get; set; } = string.Empty;

    /// <summary>Repetición de la contraseña temporal.</summary>
    [Required(ErrorMessage = "Confirme la contraseña temporal.")]
    [Compare(nameof(ContrasenaTemporal), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña temporal")]
    public string ConfirmarContrasena { get; set; } = string.Empty;

    /// <summary>Ficha del usuario elegido.</summary>
    public UsuarioDetalle? Detalle { get; set; }
    /// <summary>Usuarios para la lista desplegable.</summary>
    public List<SelectListItem> Usuarios { get; set; } = new();
}

/// <summary>Consulta de usuarios por rol (HU 9).</summary>
public class UsuariosPorRolViewModel
{
    /// <summary>Rol consultado.</summary>
    public string? RolId { get; set; }
    /// <summary>Sede filtrada.</summary>
    public int? SedeId { get; set; }
    /// <summary>Nombre del rol, para el título.</summary>
    public string? NombreRol { get; set; }
    /// <summary>Usuarios del rol.</summary>
    public List<UsuarioPorRolItem> Usuarios { get; set; } = new();
    /// <summary>Roles para la lista desplegable.</summary>
    public List<SelectListItem> Roles { get; set; } = new();
    /// <summary>Sedes para el filtro.</summary>
    public List<SelectListItem> Sedes { get; set; } = new();
}

// ---------- Roles y permisos ----------

/// <summary>Una fila de la matriz de permisos: un módulo y sus cuatro acciones.</summary>
public class PermisoFilaViewModel
{
    /// <summary>Id del módulo.</summary>
    public int ModuloId { get; set; }
    /// <summary>Clave del módulo (por ejemplo «Estudiantes»).</summary>
    public string Clave { get; set; } = string.Empty;
    /// <summary>Nombre visible del módulo.</summary>
    public string Nombre { get; set; } = string.Empty;
    /// <summary>Permiso de consultar.</summary>
    public bool Consultar { get; set; }
    /// <summary>Permiso de crear.</summary>
    public bool Crear { get; set; }
    /// <summary>Permiso de editar.</summary>
    public bool Editar { get; set; }
    /// <summary>Permiso de eliminar.</summary>
    public bool Eliminar { get; set; }
}

/// <summary>Formulario de rol: datos, alcances por sede y matriz de permisos.</summary>
public class RolFormViewModel
{
    /// <summary>Id del rol (null al crear).</summary>
    public string? Id { get; set; }

    /// <summary>Nombre del rol.</summary>
    [Required(ErrorMessage = "Ingrese el nombre del rol.")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    [Display(Name = "Nombre del rol")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Descripción opcional.</summary>
    [StringLength(250, ErrorMessage = "Máximo 250 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    /// <summary>Qué sedes puede consultar el rol.</summary>
    [Display(Name = "Alcance de consulta")]
    public AlcanceSede AlcanceLectura { get; set; }

    /// <summary>Qué sedes puede modificar el rol.</summary>
    [Display(Name = "Alcance de modificación")]
    public AlcanceSede AlcanceEscritura { get; set; }

    /// <summary>Si cada usuario del rol debe tener exactamente una sede.</summary>
    [Display(Name = "Cada usuario de este rol debe tener exactamente una sede")]
    public bool SedeUnica { get; set; }

    /// <summary>Rol protegido del sistema (no se elimina ni pierde permisos).</summary>
    public bool EsDelSistema { get; set; }
    /// <summary>Usuarios que tienen el rol (si hay, no se puede eliminar).</summary>
    public int CantidadUsuarios { get; set; }
    /// <summary>Matriz de permisos por módulo.</summary>
    public List<PermisoFilaViewModel> Permisos { get; set; } = new();
}

// ---------- Bitácora ----------

/// <summary>Un evento de la bitácora, listo para mostrar.</summary>
public class BitacoraItem
{
    /// <summary>Fecha y hora.</summary>
    public DateTime Fecha { get; set; }
    /// <summary>Tipo de evento.</summary>
    public TipoEventoSeguridad Tipo { get; set; }
    /// <summary>Nombre del usuario afectado.</summary>
    public string Afectado { get; set; } = string.Empty;
    /// <summary>Correo del usuario afectado.</summary>
    public string? AfectadoCorreo { get; set; }
    /// <summary>Quién hizo el cambio («Sistema» si fue automático).</summary>
    public string RealizadoPor { get; set; } = string.Empty;
    /// <summary>Valor anterior.</summary>
    public string? ValorAnterior { get; set; }
    /// <summary>Valor nuevo.</summary>
    public string? ValorNuevo { get; set; }
    /// <summary>Detalle adicional.</summary>
    public string? Detalle { get; set; }
}

/// <summary>Pantalla de bitácora con sus filtros.</summary>
public class BitacoraViewModel
{
    /// <summary>Tipo de evento filtrado.</summary>
    public TipoEventoSeguridad? Tipo { get; set; }
    /// <summary>Texto buscado.</summary>
    public string? Buscar { get; set; }

    /// <summary>Fecha inicial del rango.</summary>
    [DataType(DataType.Date)]
    public DateTime? Desde { get; set; }

    /// <summary>Fecha final del rango.</summary>
    [DataType(DataType.Date)]
    public DateTime? Hasta { get; set; }

    /// <summary>Cantidad máxima de eventos que se muestran.</summary>
    public int Maximo { get; set; }
    /// <summary>Eventos encontrados.</summary>
    public List<BitacoraItem> Registros { get; set; } = new();
}
