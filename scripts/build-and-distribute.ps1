<#
  Automated build and distribution script for FinanzasPersonal.exe
  - Builds FinanzasPersonal.csproj in Release
  - Copies the resulting executable to dist/FinanzasPersonal-<timestamp>.exe
  - Cleans up older copies in dist, keeping only the latest
  - Assumes this script is located at repoRoot/scripts/build-and-distribute.ps1
#>
Param(
  [string]$ProjectFile = "FinanzasPersonal.csproj",
  [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$repoRoot = Split-Path $scriptDir -Parent
$projPath = (Join-Path $scriptDir $ProjectFile)
if(-not (Test-Path $projPath)){
  # Try repo root (one level up) where the FinanzasPersonal.csproj resides
  $parentDir = Split-Path $scriptDir -Parent
  $projPathAlt = Join-Path $parentDir "FinanzasPersonal.csproj"
  if(Test-Path $projPathAlt){
    $projPath = $projPathAlt
  } else {
    Write-Error "Project file not found: $projPath or $projPathAlt"
    exit 1
  }
}

Write-Host "Building project: $projPath -c $Configuration" -ForegroundColor Green
dotnet build "$projPath" -c $Configuration

# Locate the built executable
# Prefer publishing as a single-file exe to ensure a deterministic artifact
$publishDir = Join-Path (Split-Path $projPath -Parent) "bin\Release\net8.0-windows\publish"
dotnet publish "$projPath" -c $Configuration -r win-x64 /p:PublishSingleFile=true
$exePath = Join-Path $publishDir "FinanzasPersonal.exe"
if(-not (Test-Path $exePath)){
  # Fallback: search for the exe in publish directory or bin
  $found = Get-ChildItem -Path (Join-Path (Split-Path $projPath -Parent) "bin\\Release") -Filter "FinanzasPersonal.exe" -Recurse -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  if($found){ $exePath = $found.FullName }
}
if(-not (Test-Path $exePath)){
  Write-Error "Executable not found after build. Looked at: $publishDir"
  exit 2
}

Write-Host "Found executable: $exePath" -ForegroundColor Cyan

# Prepare dist folder at repo root
$distDir = Join-Path $repoRoot "dist"
if(-not (Test-Path $distDir)){
  New-Item -ItemType Directory -Path $distDir | Out-Null
}

$ts = Get-Date -Format "yyyyMMdd-HHmmss"
$destPath = Join-Path $distDir ("FinanzasPersonal-" + $ts + ".exe")
Copy-Item -Path $exePath -Destination $destPath -Force

# Cleanup older exes in dist, keep only latest
$existing = Get-ChildItem -Path $distDir -Filter "FinanzasPersonal-*.exe" | Sort-Object LastWriteTime -Descending
if($existing.Count -gt 1){
  $latest = $existing[0].FullName
  foreach($f in $existing){
    if($f.FullName -ne $latest){ Remove-Item $f.FullName -Force }
  }
}

Write-Host "Distributed executable: $destPath" -ForegroundColor Green
exit 0
