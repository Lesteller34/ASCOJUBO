@echo off
rem Arranca la aplicacion 25 segundos y guarda toda su salida en herramientas\arranque.log
chcp 65001 >nul
set "LOG=%~dp0arranque.log"
cd /d "%~dp0..\src\Ascojubo.Web"
set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=https://localhost:7120;http://localhost:5003"
echo ==== %date% %time% ==== > "%LOG%"
start "" /b cmd /c "bin\Debug\net8.0\Ascojubo.Web.exe >> "%LOG%" 2>&1"
timeout /t 25 >nul
tasklist /fi "imagename eq Ascojubo.Web.exe" | find /i "Ascojubo.Web.exe" >nul && (echo ESTADO: SIGUE_CORRIENDO >> "%LOG%") || (echo ESTADO: SE_CERRO >> "%LOG%")
taskkill /f /im Ascojubo.Web.exe >nul 2>&1
echo ==== FIN ==== >> "%LOG%"
