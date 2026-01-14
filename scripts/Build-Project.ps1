# GemKB Harvester - Build & Packaging Script
# --------------------------------------------------

$projectName = "GemKB Harvester"
Write-Host "--- Packaging $projectName ---" -ForegroundColor Cyan

# 1. Clean previous builds
Write-Host "Cleaning 'publish' folder..."
$publishDir = Join-Path $PSScriptRoot "..\publish"
if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }
New-Item -ItemType Directory -Path $publishDir | Out-Null

# Project Path
$projectPath = Join-Path $PSScriptRoot "..\GemKB Harvester.csproj"

# 2. Publish Project
Write-Host "Publishing single-file executable..." -ForegroundColor Yellow
dotnet publish "$projectPath" `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:PublishReadyToRun=true `
    -o $publishDir

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nBuild Successful!" -ForegroundColor Green
    Write-Host "Executable location: $publishDir\$projectName.exe" -ForegroundColor Gray
    
    # Copy documentation to publish folder
    Write-Host "Copying documentation..."
    $docsSrc = Join-Path $PSScriptRoot "..\Docs"
    $docsDest = Join-Path $publishDir "Docs"
    Copy-Item -Path $docsSrc -Destination $docsDest -Recurse
    
    # Copy default settings
    $settingsSrc = Join-Path $PSScriptRoot "..\settings.json"
    if (Test-Path $settingsSrc) {
        Copy-Item -Path $settingsSrc -Destination $publishDir
    }
    
    Write-Host "Packaging complete." -ForegroundColor Green
}
else {
    Write-Host "`nBuild Failed with exit code $LASTEXITCODE" -ForegroundColor Red
}
