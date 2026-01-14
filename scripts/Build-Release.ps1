# Script de Construcción y Empaquetado - Finanzas Personal AI
$ErrorActionPreference = "Stop"
$projectRoot = Resolve-Path "$PSScriptRoot\.."
$outputDir = Join-Path $projectRoot "Releases"
$version = "2.1.0"

Write-Host "🚀 Iniciando Build v$version..." -ForegroundColor Cyan

# 1. Limpieza
if (Test-Path $outputDir) { Remove-Item $outputDir -Recurse -Force }
New-Item -ItemType Directory -Path $outputDir | Out-Null

# 2. Crear Versión Portable (ZIP)
Write-Host "`n📦 Generando Versión Portable..." -ForegroundColor Yellow
$portableDir = Join-Path $outputDir "Portable"
dotnet publish "$projectRoot\FinanzasPersonal.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $portableDir

# Comprimir
$zipPath = Join-Path $outputDir "FinanzasPersonalAI_v${version}_Portable.zip"
Compress-Archive -Path "$portableDir\*" -DestinationPath $zipPath
Write-Host "✅ Portable ZIP creado: $zipPath" -ForegroundColor Green

# 3. Crear Instalador MSI (WiX Toolset)
Write-Host "`n💿 Generando Instalador MSI..." -ForegroundColor Yellow

# Verificar si WiX está en el PATH (heat, candle, light)
if (Get-Command "heat" -ErrorAction SilentlyContinue) {
    $msiSourceDir = Join-Path $outputDir "MsiSource"
    $installerDir = Join-Path $projectRoot "Installer"
    
    # Publicar para MSI (Multi-file para mejor harvesting)
    dotnet publish "$projectRoot\FinanzasPersonal.csproj" `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=false `
        -o $msiSourceDir

    # A. Harvest (Recolectar archivos)
    Write-Host "   - Harvesting files..."
    heat dir "$msiSourceDir" `
        -dr INSTALLFOLDER `
        -cg PublishedComponents `
        -gg -g1 -sf -srd `
        -var "var.PublishDir" `
        -out "$installerDir\Components.wxs"

    # B. Compile (Candle)
    Write-Host "   - Compiling WiX sources..."
    candle "$installerDir\Product.wxs" "$installerDir\Components.wxs" `
        -dPublishDir="$msiSourceDir" `
        -dProjectDir="$projectRoot" `
        -out "$outputDir\" `
        -arch x64

    # C. Link (Light)
    Write-Host "   - Linking MSI..."
    light "$outputDir\Product.wixobj" "$outputDir\Components.wixobj" `
        -out "$outputDir\FinanzasPersonalAI_Setup_v${version}.msi" `
        -b "$msiSourceDir" `
        -spdb

    # Limpieza de archivos intermedios
    Remove-Item "$outputDir\*.wixobj" -ErrorAction SilentlyContinue
    Remove-Item "$outputDir\*.wixpdb" -ErrorAction SilentlyContinue
    Remove-Item "$installerDir\Components.wxs" -ErrorAction SilentlyContinue
    Remove-Item $msiSourceDir -Recurse -Force

    Write-Host "✅ Instalador MSI creado: $outputDir\FinanzasPersonalAI_Setup_v${version}.msi" -ForegroundColor Green
}
else {
    Write-Host "⚠️ WiX Toolset no detectado en el PATH." -ForegroundColor Red
    Write-Host "   Para generar el MSI, instala WiX Toolset v3.11 o superior."
    Write-Host "   Descarga: https://wixtoolset.org/releases/"
    Write-Host "   (La versión Portable ZIP se generó correctamente)"
}

Write-Host "`n🎉 Proceso finalizado." -ForegroundColor Cyan
Invoke-Item $outputDir