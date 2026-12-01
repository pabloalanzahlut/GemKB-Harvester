@echo off
title Finanzas Personal - Auto Watch (Simple)
echo ============================================
echo   Finanzas Personal - Auto Build Watch
echo ============================================
echo.
echo El sistema compilara automaticamente
echo cada vez que guardes cambios.
echo.
echo IMPORTANTE: Cierra la aplicacion manualmente
echo antes de ejecutar este script.
echo.
echo Presiona Ctrl+C para detener...
echo ============================================
echo.
cd /d "C:\Users\Alan\source\repos\GemKB Harvester"
dotnet watch --project "FinanzasPersonal.csproj" run
pause
