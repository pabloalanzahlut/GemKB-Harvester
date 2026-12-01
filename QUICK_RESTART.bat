@echo off
title Finanzas Personal - Quick Restart
echo ============================================
echo   Finanzas Personal - Quick Restart
echo ============================================
echo.

cd /d "C:\Users\Alan\source\repos\GemKB Harvester"

echo [INFO] Cerrando aplicacion...
taskkill /F /IM FinanzasPersonal.exe >NUL 2>&1
timeout /t 2 /nobreak >NUL

echo [INFO] Compilando proyecto...
dotnet build --no-incremental >NUL 2>&1

if %ERRORLEVEL% EQU 0 (
    echo [INFO] Compilacion exitosa.
    echo [INFO] Iniciando aplicacion...
    start "" "bin\Debug\net9.0-windows10.0.19041.0\FinanzasPersonal.exe"
    echo [INFO] Aplicacion iniciada.
) else (
    echo [ERROR] Error en compilacion. Ver errores arriba.
    pause
)
