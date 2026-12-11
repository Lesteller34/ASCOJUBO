using System.Globalization;
using Ascojubo.Web.Authorization;
using Ascojubo.Web.Data;
using Ascojubo.Web.Data.Semilla;
using Ascojubo.Web.Middleware;
using Ascojubo.Web.Models.Entidades;
using Ascojubo.Web.Seguridad;
using Ascojubo.Web.Services;
using Ascojubo.Web.Services.Academico;
using Ascojubo.Web.Services.Admin;
using Ascojubo.Web.Services.Certificaciones;
using Ascojubo.Web.Services.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de datos ----------
var cadena = builder.Configuration.GetConnectionString("Ascojubo")
             ?? throw new InvalidOperationException("Falta la cadena de conexión 'Ascojubo' en appsettings.json.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadena));

// ---------- Identity: usuarios, roles y contraseñas ----------
// El hash de contraseñas es el de Identity (formato v3): PBKDF2 con HMAC-SHA512 y sal aleatoria.
builder.Services
    .AddIdentity<Usuario, Rol>(o =>
    {
        // Política RF-009: al menos 8 caracteres, con letras y números (las letras las valida LetrasYNumerosValidator).
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredUniqueChars = 1;

        // Bloqueo temporal ante intentos fallidos.
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.Lockout.AllowedForNewUsers = true;

        // No se pueden registrar dos usuarios con el mismo correo (HU 6).
        o.User.RequireUniqueEmail = true;
        o.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<ErroresIdentityEs>()
    .AddPasswordValidator<LetrasYNumerosValidator>()
    .AddClaimsPrincipalFactory<FabricaClaimsUsuario>();

// Cada minuto se revisa el security stamp: si la Administradora desactiva a un usuario o le cambia
// el rol, la sede o la contraseña, su sesión abierta se cierra en, como máximo, un minuto.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

var minutosInactividad = builder.Configuration.GetValue("Seguridad:MinutosInactividad", 20);
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = ".Ascojubo.Sesion";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.LoginPath = "/Cuenta/Login";
    o.LogoutPath = "/Cuenta/Logout";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    // Cierre de sesión por inactividad (RNF-002).
    o.ExpireTimeSpan = TimeSpan.FromMinutes(minutosInactividad);
    o.SlidingExpiration = true;
});

// ---------- Autorización ----------
builder.Services.AddAuthorization(o =>
{
    // Todo requiere sesión iniciada, salvo lo marcado con [AllowAnonymous].
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermisoPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermisoHandler>();

// ---------- Servicios propios ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IPermisoService, PermisoService>();
builder.Services.AddScoped<IAccesoSedeService, AccesoSedeService>();
builder.Services.AddScoped<IBitacoraService, BitacoraService>();
builder.Services.AddScoped<InicializadorDatos>();

// Módulo Administrador (RF-003, RF-009)
builder.Services.AddScoped<IUsuarioAdminService, UsuarioAdminService>();
builder.Services.AddScoped<IRolAdminService, RolAdminService>();

// Estudiantes, profesores y catálogo de cursos (RF-001, RF-002, parte de RF-004)
builder.Services.AddScoped<IEstudianteService, EstudianteService>();
builder.Services.AddScoped<IProfesorService, ProfesorService>();
builder.Services.AddScoped<ICursoService, CursoService>();

// Períodos, grupos, matrícula y notas (RF-004, RF-005, RF-006)
builder.Services.AddScoped<IPeriodoService, PeriodoService>();
builder.Services.AddScoped<IGrupoService, GrupoService>();
builder.Services.AddScoped<IMatriculaService, MatriculaService>();

// Certificaciones en PDF (RF-007) y reportes consolidados (RF-008)
builder.Services.AddSingleton<IGeneradorPdfCertificado, GeneradorPdfCertificado>();
builder.Services.AddScoped<ICertificadoService, CertificadoService>();
builder.Services.AddScoped<IReporteService, ReporteService>();

builder.Services.AddControllersWithViews(o =>
{
    // Protección CSRF en todos los formularios POST.
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
    o.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(_ => "Este campo es obligatorio.");
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((valor, _) => $"El valor «{valor}» no es válido.");
    o.ModelBindingMessageProvider.SetValueIsInvalidAccessor(valor => $"El valor «{valor}» no es válido.");
    o.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() => "Este campo es obligatorio.");
});

// PDFsharp (certificados): usar las fuentes instaladas en Windows (Arial).
// Si el sistema se instala en un servidor Linux, habría que configurar un FontResolver.
PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;

var app = builder.Build();

// ---------- Datos semilla ----------
// Si la base de datos no está disponible o falta configuración, se registra el error y la aplicación
// arranca igual (en lugar de caerse con el error 500.30 de IIS sin ninguna explicación).
using (var alcance = app.Services.CreateScope())
{
    try
    {
        // Crea o actualiza las tablas aplicando las migraciones pendientes.
        await alcance.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await alcance.ServiceProvider.GetRequiredService<InicializadorDatos>().EjecutarAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogCritical(ex, "No se pudo inicializar la base de datos. Revise la cadena de conexión 'Ascojubo' y la configuración 'Semilla'.");
    }
}

// ---------- Cultura: Costa Rica (fechas dd/MM/yyyy) ----------
// Se usa el punto como separador decimal para que coincida con la validación del navegador.
var cultura = new CultureInfo("es-CR");
cultura.NumberFormat.NumberDecimalSeparator = ".";
cultura.NumberFormat.NumberGroupSeparator = ",";
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

// ---------- Canal de solicitudes ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Panel/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new[] { cultura },
    SupportedUICultures = new[] { cultura }
});

app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<ForzarCambioContrasenaMiddleware>();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Panel}/{action=Index}/{id?}");

app.Run();
