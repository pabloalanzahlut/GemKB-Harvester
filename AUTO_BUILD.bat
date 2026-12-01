@echo off
title Finanzas Personal - Auto Build
echo ============================================
echo   Finanzas Personal - Auto Build Watch
echo ============================================
echo.
echo El sistema compilara automaticamente
echo cada vez que guardes cambios.
echo.
echo Presiona Ctrl+C para detener...
echo ============================================
echo.

cd /d "C:\Users\Alan\source\repos\GemKB Harvester"

REM Check if FinanzasPersonal.exe is running
tasklist /FI "IMAGENAME eq FinanzasPersonal.exe" 2>NUL | find /I /N "FinanzasPersonal.exe">NUL
if "%ERRORLEVEL%"=="0" (
    echo [INFO] Detectada instancia en ejecucion. Cerrando...
    taskkill /F /IM FinanzasPersonal.exe >NUL 2>&1
    timeout /t 2 /nobreak >NUL
)

echo [INFO] Iniciando dotnet watch...
echo.

dotnet watch --project "FinanzasPersonal.csproj" run

pause
