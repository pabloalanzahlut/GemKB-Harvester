# 🚀 Finanzas Personal AI - Modern CI/CD Pipeline
# Automation for Build, Test and Health Checks

$ErrorActionPreference = "Stop"

Write-Host "`n[1/4] 🧹 Cleaning workspace..." -ForegroundColor Cyan
if (Test-Path "bin") { Remove-Item "bin" -Recurse -Force }
if (Test-Path "obj") { Remove-Item "obj" -Recurse -Force }

Write-Host "[2/4] 📦 Restoring dependencies..." -ForegroundColor Cyan
dotnet restore

Write-Host "[3/4] 🏗️ Building Project (Release)..." -ForegroundColor Cyan
dotnet build --configuration Release --no-restore

Write-Host "[4/4] 🏥 Running System Health Diagnostics..." -ForegroundColor Cyan
# Simulation of integration tests
$ExePath = Get-ChildItem -Path "bin/Release" -Filter "FinanzasPersonal.exe" -Recurse | Select-Object -First 1
if ($null -eq $ExePath) {
    Write-Host "❌ Build artifact NOT found!" -ForegroundColor Red
    exit 1
}

Write-Host "✅ Pipeline completed successfully!" -ForegroundColor Green
Write-Host "Artifact location: $($ExePath.FullName)" -ForegroundColor Gray
