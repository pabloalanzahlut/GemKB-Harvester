# Finanzas Personal - Auto Build (PowerShell Enhanced)
$ErrorActionPreference = "Stop"
$ProjectDir = "C:\Users\Alan\source\repos\GemKB Harvester"
$ProjectFile = "FinanzasPersonal.csproj"
$Executable = "FinanzasPersonal.exe"

function Write-Header {
    Clear-Host
    Write-Host "============================================" -ForegroundColor Cyan
    Write-Host "  Finanzas Personal - Auto Build Watch" -ForegroundColor Cyan
    Write-Host "============================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "El sistema compilara automaticamente" -ForegroundColor Yellow
    Write-Host "cada vez que guardes cambios." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Presiona Ctrl+C para detener..." -ForegroundColor Gray
    Write-Host "============================================" -ForegroundColor Cyan
    Write-Host ""
}

function Stop-RunningProcess {
    Write-Host "[INFO] Verificando procesos en ejecucion..." -ForegroundColor Cyan

    $process = Get-Process -Name "FinanzasPersonal" -ErrorAction SilentlyContinue

    if ($process) {
        Write-Host "[INFO] Detectada instancia en ejecucion. Cerrando..." -ForegroundColor Yellow

        try {
            Stop-Process -Name "FinanzasPersonal" -Force -ErrorAction Stop
            Start-Sleep -Seconds 2
            Write-Host "[INFO] Proceso terminado exitosamente." -ForegroundColor Green
        }
        catch {
            Write-Host "[ERROR] No se pudo cerrar el proceso: $_" -ForegroundColor Red
        }
    }
    else {
        Write-Host "[INFO] Ningun proceso en ejecucion." -ForegroundColor Green
    }
}

function Start-Watch {
    Write-Host "[INFO] Iniciando dotnet watch..." -ForegroundColor Cyan
    Write-Host ""

    try {
        Push-Location $ProjectDir
        dotnet watch --project $ProjectFile run
    }
    catch {
        Write-Host "[ERROR] Error al ejecutar dotnet watch: $_" -ForegroundColor Red
    }
    finally {
        Pop-Location
    }
}

# Main execution
Write-Header
Stop-RunningProcess
Start-Watch
