using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Models.Enums;
using Ascojubo.Web.Services;
using Ascojubo.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Ascojubo.Web.Controllers;

/// <summary>Inicio y cierre de sesión, aviso «¿Olvidó su contraseña?» y definición de contraseña nueva (HU 5, HU 11).</summary>
public class CuentaController : Controller
{
    /// <summary>Mismo mensaje para usuario inexistente o contraseña incorrecta, para no revelar qué cuentas existen.</summary>
    private const string MensajeGenerico = "Usuario o contraseña incorrectos.";

    // Administrador de usuarios, de sesiones y bitácora de seguridad.
    private readonly UserManager<Usuario> _usuarios;
    private readonly SignInManager<Usuario> _sesion;
    private readonly IBitacoraService _bitacora;

    /// <summary>Recibe las dependencias por inyección.</summary>
    public CuentaController(UserManager<Usuario> usuarios, SignInManager<Usuario> sesion, IBitacoraService bitacora)
    {
        _usuarios = usuarios;
        _sesion = sesion;
        _bitacora = bitacora;
    }

    /// <summary>GET: pantalla de inicio de sesión (con aviso si la sesión anterior se cerró por inactividad).</summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, bool expirada = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Panel");
        }

        ViewBag.SesionExpirada = expirada;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    /// <summary>POST: valida usuario y contraseña, cuenta activa, bloqueo y contraseña temporal de un solo uso.</summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = await _usuarios.FindByNameAsync(modelo.Usuario.Trim());
        if (usuario is null)
        {
            // Mensaje genérico: no se revela si el usuario existe (HU 5).
            ModelState.AddModelError(string.Empty, MensajeGenerico);
            return View(modelo);
        }

        // Valida la contraseña y cuenta los intentos fallidos (bloqueo temporal tras varios intentos).
        var resultado = await _sesion.CheckPasswordSignInAsync(usuario, modelo.Contrasena, lockoutOnFailure: true);

        if (resultado.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "La cuenta está bloqueada temporalmente por varios intentos fallidos. Intente de nuevo en 15 minutos.");
            return View(modelo);
        }

        if (!resultado.Succeeded)
        {
            ModelState.AddModelError(string.Empty, MensajeGenerico);
            return View(modelo);
        }

        // A partir de aquí la contraseña es correcta: se puede dar un mensaje específico.
        if (!usuario.Activo)
        {
            ModelState.AddModelError(string.Empty,
                "Su cuenta está desactivada. Comuníquese con la Administradora del sistema.");
            return View(modelo);
        }

        if (usuario.DebeCambiarContrasena)
        {
            // RF-009: la contraseña temporal sirve para un solo inicio de sesión.
            if (usuario.ContrasenaTemporalUsada)
            {
                ModelState.AddModelError(string.Empty,
                    "La contraseña temporal ya fue utilizada. Solicite un nuevo restablecimiento a la Administradora del sistema.");
                return View(modelo);
            }

            usuario.ContrasenaTemporalUsada = true;
            await _usuarios.UpdateAsync(usuario);
        }

        // Cookie de sesión (no persistente): se cierra al cerrar el navegador o por inactividad.
        await _sesion.SignInAsync(usuario, isPersistent: false);

        if (usuario.DebeCambiarContrasena)
        {
            return RedirectToAction(nameof(DefinirContrasena));
        }

        if (!string.IsNullOrEmpty(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
        {
            return LocalRedirect(modelo.ReturnUrl);
        }

        return RedirectToAction("Index", "Panel");
    }

    /// <summary>POST: cierra la sesión.</summary>
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _sesion.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    /// <summary>GET: pantalla «¿Olvidó su contraseña?», que indica contactar a la Administradora (RF-009).</summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult OlvidoContrasena() => View();

    /// <summary>GET: formulario obligatorio para definir una contraseña nueva.</summary>
    [HttpGet]
    public async Task<IActionResult> DefinirContrasena()
    {
        var usuario = await _usuarios.GetUserAsync(User);
        if (usuario is null)
        {
            await _sesion.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        if (!usuario.DebeCambiarContrasena)
        {
            return RedirectToAction("Index", "Panel");
        }

        return View(new DefinirContrasenaViewModel());
    }

    /// <summary>POST: guarda la contraseña nueva (distinta de la temporal) y quita la marca de cambio obligatorio.</summary>
    [HttpPost]
    public async Task<IActionResult> DefinirContrasena(DefinirContrasenaViewModel modelo)
    {
        var usuario = await _usuarios.GetUserAsync(User);
        if (usuario is null)
        {
            await _sesion.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        if (!usuario.DebeCambiarContrasena)
        {
            return RedirectToAction("Index", "Panel");
        }

        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        // La nueva no puede ser igual a la temporal. Se compara contra el hash guardado,
        // así la temporal nunca se almacena en texto.
        if (await _usuarios.CheckPasswordAsync(usuario, modelo.NuevaContrasena))
        {
            ModelState.AddModelError(nameof(modelo.NuevaContrasena),
                "La nueva contraseña debe ser distinta de la contraseña temporal.");
            return View(modelo);
        }

        // Se usa un token de restablecimiento interno: valida la política y cambia el security stamp.
        var token = await _usuarios.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await _usuarios.ResetPasswordAsync(usuario, token, modelo.NuevaContrasena);
        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(nameof(modelo.NuevaContrasena), error.Description);
            }

            return View(modelo);
        }

        usuario.DebeCambiarContrasena = false;
        usuario.ContrasenaTemporalUsada = false;
        await _usuarios.UpdateAsync(usuario);

        await _bitacora.RegistrarAsync(TipoEventoSeguridad.CambioContrasena, usuario.Id, usuario.Id,
            detalle: "El usuario definió su contraseña después de un restablecimiento.");

        // Renueva la cookie con los claims actualizados (ya sin la marca de cambio obligatorio).
        await _sesion.RefreshSignInAsync(usuario);

        TempData["Exito"] = "Su contraseña se guardó correctamente.";
        return RedirectToAction("Index", "Panel");
    }

    /// <summary>GET: pantalla de acceso denegado (sin permiso para la acción).</summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccesoDenegado() => View();
}
