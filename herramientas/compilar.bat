@echo off
rem Compila la solucion, crea la migracion pendiente (si hay cambios en el modelo), actualiza la base de datos
rem y deja todo el resultado en herramientas\compilar.log
rem Para cada modulo nuevo se cambia solo el nombre de la migracion:
set "MIGRACION=CertificacionesReportes"

chcp 65001 >nul
cd /d "%~dp0.."
set "LOG=%~dp0compilar.log"
set "PATH=%PATH%;%USERPROFILE%\.dotnet\tools"

rem Si la aplicacion esta corriendo, el archivo .exe queda bloqueado y la compilacion falla.
taskkill /f /im Ascojubo.Web.exe >nul 2>&1

echo ==== %date% %time% ==== > "%LOG%"
echo ---- SDK ---- >> "%LOG%"
dotnet --list-sdks >> "%LOG%" 2>&1

echo ---- DOTNET-EF ---- >> "%LOG%"
dotnet ef --version >nul 2>&1 || dotnet tool install --global dotnet-ef --version 8.0.11 >> "%LOG%" 2>&1

echo ---- BUILD ---- >> "%LOG%"
dotnet build ASCOJUBO.sln -nologo >> "%LOG%" 2>&1
if errorlevel 1 (
    echo RESULTADO: BUILD_FALLO >> "%LOG%"
    goto fin
)
echo RESULTADO: BUILD_OK >> "%LOG%"

echo ---- SECRETO ---- >> "%LOG%"
rem Solo se verifica que exista; el valor no se escribe en el log.
dotnet user-secrets list --project src\Ascojubo.Web 2>nul | findstr /c:"Semilla:Administradora:ContrasenaInicial" >nul && (echo SECRETO_OK >> "%LOG%") || (echo SECRETO_FALTA >> "%LOG%")

echo ---- MIGRACIONES ---- >> "%LOG%"
if not exist "src\Ascojubo.Web\Data\Migrations" (
    dotnet ef migrations add Inicial --project src\Ascojubo.Web --output-dir Data/Migrations --no-build >> "%LOG%" 2>&1
)
dotnet ef migrations has-pending-model-changes --project src\Ascojubo.Web --no-build >> "%LOG%" 2>&1
if errorlevel 1 (
    echo Hay cambios en el modelo: se crea la migracion %MIGRACION% >> "%LOG%"
    dotnet ef migrations add %MIGRACION% --project src\Ascojubo.Web --output-dir Data/Migrations >> "%LOG%" 2>&1
)
dotnet ef migrations list --project src\Ascojubo.Web --no-build >> "%LOG%" 2>&1
dotnet ef database update --project src\Ascojubo.Web >> "%LOG%" 2>&1
if errorlevel 1 (
    echo RESULTADO: MIGRACION_FALLO >> "%LOG%"
) else (
    echo RESULTADO: MIGRACION_OK >> "%LOG%"
)

:fin
echo ==== FIN ==== >> "%LOG%"
echo Listo. Resultado en herramientas\compilar.log
timeout /t 5 >nul
