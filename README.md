# ASCOJUBO - Sistema de Gestión

Aplicación web para la gestión académica y administrativa de las sedes de ASCOJUBO
(TFG, Bachillerato en Ingeniería Informática, UNED).

**Tecnología:** C# / .NET 8, ASP.NET Core MVC (Razor), Entity Framework Core (Code First),
SQL Server Express / LocalDB, ASP.NET Core Identity, Bootstrap.

## Requisitos

- .NET 8 SDK
- SQL Server Express o LocalDB (viene con Visual Studio)
- Herramienta de EF Core: `dotnet tool install --global dotnet-ef --version 8.0.11`

## Primera ejecución

Desde la carpeta raíz (donde está `ASCOJUBO.sln`):

```powershell
dotnet restore
dotnet build

# Contraseña temporal de la cuenta inicial de la Administradora (no se guarda en el código)
dotnet user-secrets set "Semilla:Administradora:ContrasenaInicial" "Inicio2027" --project src/Ascojubo.Web

# Crear la migración inicial y la base de datos
dotnet ef migrations add Inicial --project src/Ascojubo.Web --output-dir Data/Migrations
dotnet ef database update --project src/Ascojubo.Web

# Ejecutar
dotnet run --project src/Ascojubo.Web --launch-profile https
```

Al arrancar se cargan los datos semilla: 3 sedes, 6 módulos, 4 roles con sus permisos y la cuenta
`admin@ascojubo.org` (configurable en `appsettings.json`). En el primer ingreso el sistema obliga a
definir una contraseña nueva.

Para usar SQL Server Express en lugar de LocalDB, cambie la cadena de conexión `Ascojubo` en
`appsettings.json`, por ejemplo:
`Server=.\SQLEXPRESS;Database=AscojuboDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True`

## Estructura

```
src/Ascojubo.Web/
  Authorization/   permisos por módulo y acción (atributo [Permiso]), constantes de módulos y roles
  Controllers/     controladores MVC
  Data/            AppDbContext, configuraciones Fluent API, migraciones y datos semilla
  Middleware/      cambio obligatorio de contraseña temporal (RF-009)
  Models/          entidades y enumeraciones
  Seguridad/       ajustes de Identity (claims, política de contraseña, mensajes en español)
  Services/        reglas de negocio y acceso por sede
  ViewModels/      modelos de las vistas
  Views/, wwwroot/ vistas Razor y recursos estáticos
```
