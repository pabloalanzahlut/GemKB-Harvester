# Script: Run-App.ps1
# Propósito: Orquestador para validar, compilar y ejecutar la aplicación rápidamente.

$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "🚀 FINANZAS PERSONAL AI - LAUNCHER" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

# 1. Validar Modelos (Integridad de código)
Write-Host "`n[1/3] 🔍 Verificando Modelos..." -ForegroundColor Yellow
./Validate-Models.ps1
if ($LASTEXITCODE -ne 0) { Write-Error "Falló la validación de modelos."; exit 1 }

# 2. Compilar y Validar Entorno
Write-Host "`n[2/3] 🔨 Compilando última versión..." -ForegroundColor Yellow
dotnet build FinanzasPersonal.csproj --nologo --verbosity quiet
if ($LASTEXITCODE -ne 0) { Write-Error "Falló la compilación."; exit 1 }

Write-Host "`n[2/3] 🛠️  Verificando Entorno..." -ForegroundColor Yellow
./Validate-Finanzas.ps1
if ($LASTEXITCODE -ne 0) { Write-Error "Falló la validación de entorno/compilación."; exit 1 }

# 3. Ejecutar Aplicación
Write-Host "`n[3/3] ▶️  Iniciando Aplicación..." -ForegroundColor Green

# Intentar ejecutar directamente el binario si existe para mayor velocidad, sino dotnet run
$binPath = ".\bin\Debug\net9.0-windows\FinanzasPersonal.exe"
if (Test-Path $binPath) {
    Start-Process $binPath
} else {
    dotnet run --project FinanzasPersonal.csproj
}