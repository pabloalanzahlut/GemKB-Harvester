# Script para generar datos de prueba para GemKB Harvester
$contextPath = Join-Path $PSScriptRoot "context"
if (!(Test-Path $contextPath)) { New-Item -ItemType Directory -Path $contextPath | Out-Null }

$files = @(
    "FASE 1 ANALISIS.xlsx", "FASE 2 ANALISIS.xlsx", 
    "FASE 3 ANALISIS.xlsx", "FASE 4 ANALISIS.xlsx",
    "VISION FASES GEMINI.txt", "VISION FASES COPILOT.txt", "VISION FASES DEEPSEEK.txt"
)

Write-Host "--- Generando Archivos de Contexto Dummy ---" -ForegroundColor Cyan

foreach ($f in $files) {
    $p = Join-Path $contextPath $f
    if (!(Test-Path $p)) {
        "CONTENIDO SIMULADO PARA PRUEBAS: $f" | Out-File $p
        Write-Host "[+] Creado: $f" -ForegroundColor Green
    } else {
        Write-Host "[=] Existe: $f" -ForegroundColor Gray
    }
}