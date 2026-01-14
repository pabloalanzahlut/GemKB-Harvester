# GemKB Harvester - Environment Validation Script
# --------------------------------------------------

$projectName = "GemKB Harvester"
Write-Host "--- Validating Environment for $projectName ---" -ForegroundColor Cyan

# 1. Check .NET Runtime
Write-Host "[1/4] Checking .NET Runtime..." -NoNewline
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($dotnet) {
    $version = dotnet --version
    Write-Host " OK ($version)" -ForegroundColor Green
}
else {
    Write-Host " FAILED" -ForegroundColor Red
    Write-Host "      Please install .NET 6.0 SDK or higher." -ForegroundColor Yellow
}

# 2. Check settings.json
Write-Host "[2/4] Checking settings.json..." -NoNewline
$settingsPath = Join-Path $PSScriptRoot "..\settings.json"
if (Test-Path $settingsPath) {
    Write-Host " OK" -ForegroundColor Green
}
else {
    Write-Host " WARNING" -ForegroundColor Yellow
    Write-Host "      settings.json not found in root. The app will create a default one on launch." -ForegroundColor Gray
}

# 3. Check for Project File
Write-Host "[3/4] Searching for Project File..." -NoNewline
$rootPath = Resolve-Path (Join-Path $PSScriptRoot "..")
$csproj = Get-ChildItem -Path $rootPath -Filter "*.csproj"
if ($csproj) {
    Write-Host " OK ($($csproj.Name))" -ForegroundColor Green
}
else {
    Write-Host " FAILED" -ForegroundColor Red
    Write-Host "      Project file (.csproj) not found in root: $rootPath" -ForegroundColor Yellow
}

# 4. Check for critical directories
Write-Host "[4/4] Verifying Documentation..." -NoNewline
$docsPath = Join-Path $PSScriptRoot "..\Docs"
if (Test-Path $docsPath) {
    Write-Host " OK" -ForegroundColor Green
}
else {
    Write-Host " MISSING" -ForegroundColor Red
}

Write-Host "`nValidation Complete!" -ForegroundColor Cyan
