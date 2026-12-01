#Requires -Version 5.1
<#
.SYNOPSIS
    Script de diagnóstico para KDP Master Suite - FASE B

.DESCRIPTION
    Verifica requisitos del sistema para la FASE B del módulo de Transcripciones:
    - .NET 9.0 SDK instalado
    - Espacio en disco > 1GB
    - SQLite funcional
    - Dependencias de NuGet
    - Permisos de escritura

.EXAMPLE
    .\diagnostic.ps1
    .\diagnostic.ps1 -Verbose

.OUTPUTS
    Informe de diagnóstico detallado
#>

[CmdletBinding()]
param(
    [switch]$Fix,
    [switch]$SkipDotNetCheck,
    [string]$LogPath = "diagnostic.log"
)

# Inicializar logging
$LogFile = Join-Path $PSScriptRoot $LogPath
function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $logEntry = "[$timestamp] [$Level] $Message"
    Write-Host $logEntry -ForegroundColor $(switch ($Level) {
        "ERROR" { "Red" }
        "WARN"  { "Yellow" }
        "PASS"  { "Green" }
        default { "White" }
    })
    Add-Content -Path $LogFile -Value $logEntry -ErrorAction SilentlyContinue
}

Write-Log "=== Iniciando diagnóstico de FASE B: CORE SERVICES ===" "INFO"
Write-Log "Fecha: $(Get-Date)" "INFO"
Write-Log "Sistema: $([System.Environment]::OSVersion.VersionString)" "INFO"
Write-Log "Usuario: $([System.Environment]::UserName)" "INFO"
Write-Log ""

$ExitCode = 0
$Issues = @()
$Warnings = @()

# ============================================
# CHECK 1: .NET 9.0 SDK
# ============================================
Write-Log "[CHECK 1] Verificando .NET 9.0 SDK..." "INFO"

try {
    $dotnetVersion = dotnet --version 2>$null
    if ($dotnetVersion -match "^9\.") {
        Write-Log "✓ .NET SDK encontrado: $dotnetVersion" "PASS"
        
        # Verificar workloads de Windows
        $workloads = dotnet workload list 2>$null
        if ($workloads -match "maui-windows|wasm-tools|aspire") {
            Write-Log "✓ Workloads adicionales instalados" "PASS"
        }
    }
    else {
        Write-Log "✗ .NET 9.0 SDK no encontrado (versión actual: $dotnetVersion)" "ERROR"
        Write-Log "   Descargar desde: https://dotnet.microsoft.com/download/dotnet/9.0" "ERROR"
        $ExitCode = 1
        $Issues += ".NET 9.0 SDK no instalado"
    }
}
catch {
    Write-Log "✗ Error ejecutando 'dotnet --version': $_" "ERROR"
    $ExitCode = 1
    $Issues += ".NET CLI no disponible"
}

# ============================================
# CHECK 2: Espacio en disco
# ============================================
Write-Log ""
Write-Log "[CHECK 2] Verificando espacio en disco..." "INFO"

$RequiredSpaceGB = 1
$RequiredSpaceBytes = $RequiredSpaceGB * 1GB

# Verificar espacio en disco del sistema
$systemDrive = Get-WmiObject -Class Win32_LogicalDisk -Filter "DeviceID='$env:SystemDrive'"
$freeSpace = $systemDrive.FreeSpace
$freeSpaceGB = [math]::Round($freeSpace / 1GB, 2)

if ($freeSpace -gt $RequiredSpaceBytes) {
    Write-Log "✓ Espacio disponible: $freeSpaceGB GB (requerido: $RequiredSpaceGB GB)" "PASS"
}
else {
    Write-Log "✗ Espacio insuficiente: $freeSpaceGB GB (requerido: $RequiredSpaceGB GB)" "ERROR"
    $ExitCode = 1
    $Issues += "Espacio en disco insuficiente"
}

# Verificar espacio en disco del proyecto si existe
$projectPath = Join-Path $PSScriptRoot "..\src"
if (Test-Path $projectPath) {
    $projectDrive = (Resolve-Path $projectPath).Drive.Name
    $projectDisk = Get-WmiObject -Class Win32_LogicalDisk -Filter "DeviceID='$projectDrive:'"
    $projectFreeGB = [math]::Round($projectDisk.FreeSpace / 1GB, 2)
    Write-Log "✓ Espacio en disco del proyecto ($projectDrive): $projectFreeGB GB" "PASS"
}

# ============================================
# CHECK 3: SQLite
# ============================================
Write-Log ""
Write-Log "[CHECK 3] Verificando SQLite..." "INFO"

# Verificar si Microsoft.Data.Sqlite está disponible
$testSqlitePath = Join-Path $PSScriptRoot "test_sqlite.cs"
$testSqliteCode = @"
using System;
using Microsoft.Data.Sqlite;

class Test {
    static int Main() {
        try {
            using var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            var result = command.ExecuteScalar();
            Console.WriteLine($"OK:{result}");
            return 0;
        }
        catch (Exception ex) {
            Console.WriteLine($"ERROR:{ex.Message}");
            return 1;
        }
    }
}
"@

try {
    $testSqliteCode | Out-File -FilePath $testSqlitePath -Encoding UTF8 -Force
    
    # Intentar compilar y ejecutar
    $output = dotnet run --property:OutputType=Exe -- $testSqlitePath 2>&1
    
    if ($output -match "OK:1") {
        Write-Log "✓ SQLite (Microsoft.Data.Sqlite) funcional" "PASS"
    }
    else {
        Write-Log "⚠ SQLite no disponible en runtime (se instalará vía NuGet)" "WARN"
        $Warnings += "SQLite se instalará automáticamente"
    }
}
catch {
    Write-Log "⚠ No se pudo verificar SQLite: $_" "WARN"
    $Warnings += "Verificación SQLite incompleta"
}
finally {
    Remove-Item $testSqlitePath -ErrorAction SilentlyContinue
}

# ============================================
# CHECK 4: Permisos de escritura
# ============================================
Write-Log ""
Write-Log "[CHECK 4] Verificando permisos de escritura..." "INFO"

$testPaths = @(
    $PSScriptRoot,
    (Join-Path $PSScriptRoot "..\src"),
    $env:TEMP,
    [System.Environment]::GetFolderPath("LocalApplicationData")
)

foreach ($path in $testPaths) {
    if (Test-Path $path) {
        $testFile = Join-Path $path "write_test_$(Get-Random).tmp"
        try {
            [System.IO.File]::WriteAllText($testFile, "test")
            Remove-Item $testFile -ErrorAction SilentlyContinue
            Write-Log "✓ Permiso de escritura en: $path" "PASS"
        }
        catch {
            Write-Log "✗ Sin permiso de escritura en: $path" "ERROR"
            $ExitCode = 1
            $Issues += "Sin permisos de escritura en $path"
        }
    }
}

# ============================================
# CHECK 5: Dependencias de NuGet
# ============================================
Write-Log ""
Write-Log "[CHECK 5] Verificando dependencias de NuGet..." "INFO"

$csprojPath = Join-Path $PSScriptRoot "..\src\KdpMasterSuite.csproj"
if (Test-Path $csprojPath) {
    $csprojContent = Get-Content $csprojPath -Raw
    
    $requiredPackages = @(
        "Microsoft.Data.Sqlite",
        "Microsoft.Extensions.DependencyInjection",
        "Microsoft.Extensions.Logging",
        "CommunityToolkit.Mvvm",
        "Microsoft.WindowsAppSDK"
    )
    
    foreach ($package in $requiredPackages) {
        if ($csprojContent -match $package) {
            Write-Log "✓ Paquete NuGet referenciado: $package" "PASS"
        }
        else {
            Write-Log "⚠ Paquete no encontrado en .csproj: $package" "WARN"
            $Warnings += "Paquete $package no referenciado"
        }
    }
    
    # Intentar restore
    Write-Log ""
    Write-Log "Ejecutando 'dotnet restore'..." "INFO"
    try {
        Push-Location (Split-Path $csprojPath)
        $restoreOutput = dotnet restore 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Log "✓ NuGet packages restaurados exitosamente" "PASS"
        }
        else {
            Write-Log "⚠ Problemas en restore: $restoreOutput" "WARN"
            $Warnings += "Problemas al restaurar paquetes NuGet"
        }
        Pop-Location
    }
    catch {
        Write-Log "⚠ Error en dotnet restore: $_" "WARN"
    }
}
else {
    Write-Log "⚠ No se encontró archivo .csproj" "WARN"
}

# ============================================
# CHECK 6: Visual Studio / Build Tools
# ============================================
Write-Log ""
Write-Log "[CHECK 6] Verificando herramientas de compilación..." "INFO"

$vsWhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (Test-Path $vsWhere) {
    $vsInstances = & $vsWhere -products * -format json | ConvertFrom-Json
    if ($vsInstances) {
        Write-Log "✓ Visual Studio instalado:" "PASS"
        foreach ($instance in $vsInstances) {
            Write-Log "   - $($instance.displayName) ($($instance.installationVersion))" "PASS"
        }
    }
}
else {
    Write-Log "⚠ Visual Studio no encontrado (opcional, se puede usar VS Code)" "WARN"
}

# Verificar MSBuild
$msbuild = Get-Command msbuild -ErrorAction SilentlyContinue
if ($msbuild) {
    Write-Log "✓ MSBuild disponible: $($msbuild.Source)" "PASS"
}
else {
    Write-Log "⚠ MSBuild no encontrado en PATH" "WARN"
}

# ============================================
# RESUMEN
# ============================================
Write-Log ""
Write-Log "=== RESUMEN DEL DIAGNÓSTICO ===" "INFO"
Write-Log ""

if ($Issues.Count -eq 0 -and $Warnings.Count -eq 0) {
    Write-Log "✓✓✓ TODOS LOS CHECKS PASARON ✓✓✓" "PASS"
    Write-Log "El sistema está listo para la FASE B: CORE SERVICES" "PASS"
}
else {
    if ($Issues.Count -gt 0) {
        Write-Log "✗ ERRORES ENCONTRADOS ($($Issues.Count)):" "ERROR"
        foreach ($issue in $Issues) {
            Write-Log "   - $issue" "ERROR"
        }
    }
    
    if ($Warnings.Count -gt 0) {
        Write-Log ""
        Write-Log "⚠ ADVERTENCIAS ($($Warnings.Count)):" "WARN"
        foreach ($warning in $Warnings) {
            Write-Log "   - $warning" "WARN"
        }
    }
    
    Write-Log ""
    Write-Log "El sistema NO está completamente listo. Resuelve los errores antes de continuar." "ERROR"
}

Write-Log ""
Write-Log "Log guardado en: $LogFile" "INFO"
Write-Log "=== Fin del diagnóstico ===" "INFO"

exit $ExitCode
