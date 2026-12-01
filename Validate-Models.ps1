# Script: Validate-Models.ps1
# Descripción: Valida que los modelos críticos existan en la carpeta Models y no en ubicaciones temporales.

$ErrorActionPreference = "Stop"
$rootPath = $PSScriptRoot
$modelsPath = Join-Path $rootPath "Models"
$tempLibPath = Join-Path $rootPath "TempClassLib"

Write-Host "`n🔍 VALIDACIÓN DE INTEGRIDAD DE MODELOS" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan

# Lista de modelos críticos que deben existir
$criticalModels = @(
    "QueueItem.cs",
    "FinancialContext.cs",
    "BusinessContext.cs",
    "FinancialModels.cs",
    "SearchResult.cs",
    "LocalKnowledgeEntry.cs",
    "AppSettings.cs",
    "WealthOSModels.cs",
    "AssetAllocationModels.cs",
    "TaxModels.cs",
    "StressTestModels.cs",
    "RiskProfileModels.cs",
    "AnalyticsModels.cs"
)

$hasErrors = $false

# 1. Verificar carpeta Models
if (-not (Test-Path $modelsPath)) {
    Write-Host "❌ [CRITICAL] La carpeta 'Models' no existe en: $modelsPath" -ForegroundColor Red
    exit 1
}

# 2. Verificar existencia de modelos
foreach ($model in $criticalModels) {
    $targetPath = Join-Path $modelsPath $model
    if (Test-Path $targetPath) {
        Write-Host "✅ [OK] $model" -ForegroundColor Green
    } else {
        Write-Host "❌ [MISSING] $model no encontrado en Models/" -ForegroundColor Red
        $hasErrors = $true
    }
}

# 3. Verificar duplicados o archivos en TempClassLib
if (Test-Path $tempLibPath) {
    $tempFiles = Get-ChildItem -Path $tempLibPath -Filter "*.cs" -Recurse
    
    foreach ($file in $tempFiles) {
        # Ignoramos Class1.cs y archivos generados en obj/bin
        if ($file.Name -ne "Class1.cs" -and $file.FullName -notmatch "[\\/](obj|bin)[\\/]") {
            Write-Host "⚠️ [WARNING] Archivo encontrado en carpeta temporal ($($file.Directory.Name)): $($file.Name)" -ForegroundColor Yellow
            
            # Verificar si es un duplicado de un modelo real
            if ($criticalModels -contains $file.Name) {
                Write-Host "   ↳ 🛑 ¡DUPLICADO DETECTADO! Este archivo debería estar solo en Models/." -ForegroundColor Red
                $hasErrors = $true
            }
        }
    }
}

Write-Host "-------------------------------------" -ForegroundColor Cyan
if ($hasErrors) {
    Write-Host "🚫 La validación falló. Por favor corrija los errores arriba." -ForegroundColor Red
    exit 1
} else {
    Write-Host "✨ Estructura de modelos válida y limpia." -ForegroundColor Green
    exit 0
}