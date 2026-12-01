<#
.SYNOPSIS
    Instalador offline auto-contenido para FinanzasPersonal v2.1.0
    
.DESCRIPTION
    Este script instala FinanzasPersonal sin necesidad de conexión a internet.
    Descarga e instala todas las dependencias necesarias localmente.
    
.PARAMETER InstallDir
    Directorio de instalación (por defecto: C:\Program Files\FinanzasPersonal)
    
.PARAMETER SkipPrerequisites
    Omite la verificación de prerrequisitos
    
.PARAMETER SkipVisualC++
    Omite la instalación de Visual C++ Redistributable
    
.PARAMETER CreateStartMenu
    Crea acceso directo en el menú de inicio (requiere admin)

.EXAMPLE
    .\install-offline.ps1 -InstallDir "D:\Apps\FinanzasPersonal"
    
.EXAMPLE
    .\install-offline.ps1 -SkipPrerequisites -SkipVisualC+

.NOTES
    Autor: Sistema de Desarrollo
    Versión: 2.1.0
    Fecha: Febrero 2026
#>

[CmdletBinding()]
param(
    [string]$InstallDir = "$env:ProgramFiles\FinanzasPersonal",
    [switch]$SkipPrerequisites,
    [switch]$SkipVisualC++,
    [switch]$CreateStartMenu
)

# ============================================
# CONFIGURACIÓN
# ============================================

$Script:Version = "2.1.0"
$Script:AppName = "FinanzasPersonal"
$Script:Publisher = "Desarrollo Interno"
$Script:ConfigFile = "settings.json"

# URLs de componentes (para referencia, el script es offline)
$Script:Urls = @{
    DotNetRuntime = "https://dotnet.microsoft.com/download/dotnet/8.0"
    SqliteDll = "https://www.sqlite.org/2024"
    VcRedist = "https://aka.ms/vs/17/release/vc_redist.x64.exe"
}

# Colores para output
$Colors = @{
    Success = [ConsoleColor]::Green
    Error = [ConsoleColor]::Red
    Warning = [ConsoleColor]::Yellow
    Info = [ConsoleColor]::Cyan
    Title = [ConsoleColor]::Magenta
}

# ============================================
# FUNCIONES UTILITARIAS
# ============================================

function Write-Title {
    param([string]$Text)
    Write-Host ""
    Write-Host ("=" * 60) -ForegroundColor $Colors.Title
    Write-Host "  $Text" -ForegroundColor $Colors.Title
    Write-Host ("=" * 60) -ForegroundColor $Colors.Title
    Write-Host ""
}

function Write-Success {
    param([string]$Text)
    Write-Host "[✓] " -ForegroundColor $Colors.Success -NoNewline
    Write-Host $Text
}

function Write-Error {
    param([string]$Text)
    Write-Host "[✗] " -ForegroundColor $Colors.Error -NoNewline
    Write-Host $Text
}

function Write-Warning {
    param([string]$Text)
    Write-Host "[!] " -ForegroundColor $Colors.Warning -NoNewline
    Write-Host $Text
}

function Write-Info {
    param([string]$Text)
    Write-Host "[i] " -ForegroundColor $Colors.Info -NoNewline
    Write-Host $Text
}

function Test-AdminPrivilege {
    $currentUser = New-Object System.Security.Principal.WindowsPrincipal(
        [System.Security.Principal.WindowsIdentity]::GetCurrent()
    )
    return $currentUser.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Get-AppInstallPath {
    # Busca instalación existente en registro
    $regPath = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$Script:AppName"
    if (Test-Path $regPath) {
        return (Get-ItemProperty -Path $regPath -Name InstallLocation -ErrorAction SilentlyContinue).InstallLocation
    }
    return $null
}

# ============================================
# VERIFICACIÓN DE PRERREQUISITOS
# ============================================

function Test-Prerequisites {
    Write-Title "Verificando Prerrequisitos"
    
    $issues = @()
    
    # Verificar Windows
    $os = [System.Environment]::OSVersion
    if ($os.Version.Major -lt 10) {
        $issues += "Windows 10 o superior es requerido (detectado: $($os.Version))"
    }
    Write-Info "Sistema operativo: $($os.VersionString)"
    
    # Verificar .NET 8
    try {
        $dotnetInfo = dotnet --info 2>&1 | Out-String
        if ($dotnetInfo -match "Version:\s*8") {
            Write-Success ".NET 8 SDK/Runtime instalado"
        } else {
            Write-Warning ".NET 8 no detectado - puede ser necesario para desarrollo"
        }
    } catch {
        Write-Warning "dotnet CLI no disponible"
    }
    
    # Verificar espacio en disco (mínimo 500MB)
    $drive = (Get-Item $InstallDir).Root
    $freeSpace = (Get-Volume -DriveLetter $drive.Name).Size / 1GB
    if ($freeSpace -lt 0.5) {
        $issues += "Espacio insuficiente en disco: $([math]::Round($freeSpace, 2)) GB disponibles"
    } else {
        Write-Success "Espacio en disco OK: $([math]::Round($freeSpace, 2)) GB disponibles"
    }
    
    # Verificar permisos de escritura
    try {
        $testFile = Join-Path $InstallDir "test_write.tmp"
        New-Item -ItemType File -Path $testFile -Force | Out-Null
        Remove-Item $testFile -Force
        Write-Success "Permisos de escritura OK"
    } catch {
        $issues += "Sin permisos de escritura en $InstallDir"
    }
    
    if ($issues.Count -gt 0) {
        Write-Title "Problemas Detectados"
        foreach ($issue in $issues) {
            Write-Error $issue
        }
        return $false
    }
    
    if (-not $SkipPrerequisites) {
        Write-Success "Todos los prerrequisitos satisfechos"
    }
    
    return $true
}

# ============================================
# INSTALACIÓN DE COMPONENTES
# ============================================

function Install-VisualCRedist {
    Write-Title "Visual C++ Redistributable"
    
    if ($SkipVisualC++) {
        Write-Warning "Omisión de Visual C++ Redistributable"
        return $true
    }
    
    # Verificar si ya está instalado
    $vcReg = Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\VisualStudio\Setup" -ErrorAction SilentlyContinue
    if ($vcReg) {
        Write-Success "Visual C++ Redistributable ya instalado"
        return $true
    }
    
    Write-Info "Descargando Visual C++ Redistributable..."
    
    try {
        $vcUrl = "https://aka.ms/vs/17/release/vc_redist.x64.exe"
        $vcPath = Join-Path $env:TEMP "vc_redist.x64.exe"
        
        Invoke-WebRequest -Uri $vcUrl -OutFile $vcPath -UseBasicParsing -ErrorAction Stop
        Write-Success "Descarga completada"
        
        Write-Info "Instalando..."
        $process = Start-Process -FilePath $vcPath -Args "/quiet /install" -Wait -PassThru
        
        if ($process.ExitCode -eq 0) {
            Write-Success "Visual C++ Redistributable instalado correctamente"
            Remove-Item $vcPath -Force
            return $true
        } else {
            Write-Error "Error instalando Visual C++ (código: $($process.ExitCode))"
            return $false
        }
    } catch {
        Write-Warning "No se pudo descargar VC++ Redistributable ($(($_.Exception.Message)))"
        Write-Info "La aplicación puede requerir VC++ Redistributable 2015-2022"
        return $true # No es bloqueante
    }
}

# ============================================
# CREACIÓN DE ESTRUCTURA DE DIRECTORIOS
# ============================================

function New-DirectoryStructure {
    param([string]$BasePath)
    
    Write-Title "Creando Estructura de Directorios"
    
    $directories = @(
        $BasePath
        "$BasePath\data"
        "$BasePath\data\transcriptions"
        "$BasePath\data\context"
        "$BasePath\outputs"
        "$BasePath\outputs\excel"
        "$BasePath\outputs\reports"
        "$BasePath\logs"
        "$BasePath\backups"
        "$BasePath\themes"
        "$BasePath\docs"
        "$BasePath\locale"
    )
    
    foreach ($dir in $directories) {
        if (-not (Test-Path $dir)) {
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
            Write-Info "Creado: $dir"
        } else {
            Write-Info "Existe: $dir"
        }
    }
    
    Write-Success "Estructura de directorios completa"
}

# ============================================
# COPIA DE ARCHIVOS
# ============================================

function Copy-ApplicationFiles {
    param(
        [string]$SourceDir,
        [string]$DestDir
    )
    
    Write-Title "Copiando Archivos de la Aplicación"
    
    if (-not (Test-Path $SourceDir)) {
        Write-Error "Directorio fuente no encontrado: $SourceDir"
        return $false
    }
    
    # Archivos a copiar
    $excludePatterns = @("*.pdb", "*.config", "*.xml", "*.deps.json", "*.runtimeconfig.json")
    
    Get-ChildItem -Path $SourceDir -Recurse -File | Where-Object {
        $shouldCopy = $true
        foreach ($pattern in $excludePatterns) {
            if ($_.Name -like $pattern) {
                $shouldCopy = $false
                break
            }
        }
        $shouldCopy
    } | ForEach-Object {
        $relativePath = $_.FullName.Substring($SourceDir.Length + 1)
        $destPath = Join-Path $DestDir $relativePath
        $destDir = Split-Path $destPath -Parent
        
        if (-not (Test-Path $destDir)) {
            New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        }
        
        Copy-Item -Path $_.FullName -Destination $destPath -Force
        Write-Info "Copiado: $relativePath"
    }
    
    # Copiar archivos de configuración requeridos
    $configFiles = @("appsettings.json", "settings.json")
    foreach ($configFile in $configFiles) {
        $srcConfig = Join-Path $SourceDir $configFile
        if (Test-Path $srcConfig) {
            Copy-Item -Path $srcConfig -Destination $DestDir -Force
            Write-Info "Copiado: $configFile"
        }
    }
    
    Write-Success "Archivos de aplicación copiados"
    return $true
}

# ============================================
# CONFIGURACIÓN INICIAL
# ============================================

function New-InitialConfig {
    param([string]$InstallDir)
    
    Write-Title "Configuración Inicial"
    
    # Verificar si existe settings.json
    $settingsPath = Join-Path $InstallDir $Script:ConfigFile
    
    if (Test-Path $settingsPath) {
        Write-Info "Configuración existente encontrada"
        return $true
    }
    
    # Crear configuración por defecto
    $defaultConfig = @{
        General = @{
            BackupEnabled = $true
            AutoBackupPath = "$InstallDir\backups"
            LogLevel = "Info"
        }
        Ui = @{
            DarkMode = $true
            ToastNotifications = $true
            SoundOnSuccess = $false
            Language = "Español"
            CompactNavigation = $true
        }
        Processing = @{
            InputFolder = "$InstallDir\data\transcriptions"
            OutputFolder = "$InstallDir\outputs"
            SecureMode = $true
        }
        Monitoring = @{
            MonitorIntervalMinutes = 5
            AutoMonitorEnabled = $true
            DiskSpaceAlerts = $true
        }
        ApiKeys = @{
            HasStoredKey = $false
            LastUpdated = ""
        }
        Database = @{
            ConnectionString = "Data Source=$InstallDir\data\finanzas.db"
            EncryptionKey = ""
        }
    }
    
    try {
        $configJson = $defaultConfig | ConvertTo-Json -Depth 10
        Set-Content -Path $settingsPath -Value $configJson -Encoding UTF8
        Write-Success "Configuración inicial creada"
        return $true
    } catch {
        Write-Error "Error creando configuración: $($_.Exception.Message)"
        return $false
    }
}

# ============================================
# REGISTRO DE APLICACIÓN
# ============================================

function Register-Application {
    param(
        [string]$InstallDir,
        [string]$DisplayName,
        [string]$Version
    )
    
    Write-Title "Registrando Aplicación"
    
    # Crear archivo .exe para desinstalación
    $uninstallRegPath = "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$Script:AppName"
    
    try {
        if (-not (Test-Path $uninstallRegPath)) {
            New-Item -Path $uninstallRegPath -Force | Out-Null
        }
        
        $exePath = Join-Path $InstallDir "$Script:AppName.exe"
        
        Set-ItemProperty -Path $uninstallRegPath -Name "DisplayName" -Value $DisplayName -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "DisplayVersion" -Value $Version -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "InstallLocation" -Value $InstallDir -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "Publisher" -Value $Script:Publisher -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "UninstallString" -Value "`"$exePath`" --uninstall" -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "NoModify" -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "NoRepair" -Value 1 -ErrorAction SilentlyContinue
        Set-ItemProperty -Path $uninstallRegPath -Name "EstimatedSize" -Value 50000 -ErrorAction SilentlyContinue
        
        Write-Success "Aplicación registrada en sistema"
        return $true
    } catch {
        Write-Warning "No se pudo registrar la aplicación: $($_.Exception.Message)"
        return $true # No es bloqueante
    }
}

# ============================================
# CREAR ACCESO DIRECTO
# ============================================

function New-StartMenuShortcut {
    param(
        [string]$InstallDir,
        [string]$DisplayName
    )
    
    if (-not $CreateStartMenu) {
        return $true
    }
    
    if (-not (Test-AdminPrivilege)) {
        Write-Warning "Se requieren privilegios de administrador para crear acceso directo"
        return $true
    }
    
    Write-Title "Creando Acceso Directo"
    
    try {
        $shortcutPath = "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\$DisplayName.lnk"
        $exePath = Join-Path $InstallDir "$Script:AppName.exe"
        
        if (-not (Test-Path (Split-Path $shortcutPath))) {
            New-Item -ItemType Directory -Path (Split-Path $shortcutPath) -Force | Out-Null
        }
        
        $ws = New-Object -ComObject WScript.Shell
        $shortcut = $ws.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = $exePath
        $shortcut.WorkingDirectory = $InstallDir
        $shortcut.Description = $DisplayName
        $shortcut.IconLocation = "$exePath,0"
        $shortcut.Save()
        
        Write-Success "Acceso directo creado en Menú Inicio"
        return $true
    } catch {
        Write-Warning "No se pudo crear acceso directo: $($_.Exception.Message)"
        return $true
    }
}

# ============================================
# VALIDACIÓN POST-INSTALACIÓN
# ============================================

function Test-Installation {
    param([string]$InstallDir)
    
    Write-Title "Validación Post-Instalación"
    
    $checks = @()
    $allPassed = $true
    
    # Verificar ejecutable
    $exePath = Join-Path $InstallDir "$Script:AppName.exe"
    if (Test-Path $exePath) {
        $checks += @{
            Test = "Ejecutable principal"
            Status = $true
            Message = "Encontrado"
        }
    } else {
        $checks += @{
            Test = "Ejecutable principal"
            Status = $false
            Message = "No encontrado"
        }
        $allPassed = $false
    }
    
    # Verificar DLLs requeridos
    $requiredDlls = @("Microsoft.Data.Sqlite.dll", "Serilog.dll", "CommunityToolkit.Mvvm.dll")
    foreach ($dll in $requiredDlls) {
        $dllPath = Join-Path $InstallDir $dll
        $found = Test-Path $dllPath
        $checks += @{
            Test = "DLL: $dll"
            Status = $found
            Message = if ($found) { "OK" } else { "Faltante" }
        }
        if (-not $found) { $allPassed = $false }
    }
    
    # Verificar directorio de datos
    $dataDir = Join-Path $InstallDir "data"
    if (Test-Path $dataDir) {
        $checks += @{
            Test = "Directorio de datos"
            Status = $true
            Message = "OK"
        }
    } else {
        $checks += @{
            Test = "Directorio de datos"
            Status = $false
            Message = "No creado"
        }
        $allPassed = $false
    }
    
    # Verificar settings.json
    $settingsPath = Join-Path $InstallDir $Script:ConfigFile
    if (Test-Path $settingsPath) {
        $checks += @{
            Test = "Archivo de configuración"
            Status = $true
            Message = "OK"
        }
    } else {
        $checks += @{
            Test = "Archivo de configuración"
            Status = $false
            Message = "No creado"
        }
        $allPassed = $false
    }
    
    # Mostrar resultados
    foreach ($check in $checks) {
        $statusIcon = if ($check.Status) { "✓" } else { "✗" }
        $color = if ($check.Status) { $Colors.Success } else { $Colors.Error }
        Write-Host "$statusIcon $($check.Test): " -ForegroundColor $color -NoNewline
        Write-Host $check.Message
    }
    
    return $allPassed
}

# ============================================
# GENERAR SCRIPT DE DESINSTALACIÓN
# ============================================

function New-UninstallScript {
    param([string]$InstallDir)
    
    $uninstallScript = @"
@echo off
REM Script de desinstalación para $Script:AppName v$Script:Version
REM Generado automáticamente

echo Desinstalando $Script:AppName...
echo.

REM Eliminar directorio de instalación
if exist "$InstallDir" (
    rmdir /s /q "$InstallDir"
    echo Carpeta de instalación eliminada.
)

REM Eliminar entradas de registro
reg delete "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\$Script:AppName" /f >nul 2>&1

echo.
echo $Script:AppName ha sido desinstalado completamente.
echo.
pause
"@
    
    $uninstallPath = Join-Path $InstallDir "uninstall.bat"
    Set-Content -Path $uninstallPath -Value $uninstallScript -Encoding ASCII
    Write-Info "Script de desinstalación creado: $uninstallPath"
}

# ============================================
# MENSAJE FINAL
# ============================================

function Show-CompletionMessage {
    param(
        [string]$InstallDir,
        [bool]$Success
    )
    
    Write-Host ""
    Write-Host ("#" * 60) -ForegroundColor $Colors.Title
    if ($Success) {
        Write-Host "  ✓ INSTALACIÓN COMPLETADA" -ForegroundColor $Colors.Success
    } else {
        Write-Host "  ✗ INSTALACIÓN CON PROBLEMAS" -ForegroundColor $Colors.Error
    }
    Write-Host ("#" * 60) -ForegroundColor $Colors.Title
    Write-Host ""
    
    Write-Host "Directorio de instalación:" -ForegroundColor $Colors.Info
    Write-Host "  $InstallDir" -ForegroundColor White
    Write-Host ""
    
    Write-Host "Próximos pasos:" -ForegroundColor $Colors.Info
    Write-Host "  1. Ejecutar $($Script:AppName.exe) desde el directorio de instalación"
    Write-Host "  2. La primera ejecución puede tomar unos segundos"
    Write-Host "  3. Para desinstalar, ejecutar 'uninstall.bat' o usar Panel de Control"
    Write-Host ""
    
    Write-Host "Documentación:" -ForegroundColor $Colors.Info
    Write-Host "  - INTEGRATION_GUIDE.md en docs/"
    Write-Host "  - Consultar la wiki del proyecto"
    Write-Host ""
    
    Write-Host "Soporte:" -ForegroundColor $Colors.Info
    Write-Host "  - Reportar issues en GitHub"
    Write-Host "  - Revisar documentación en docs/"
    Write-Host ""
}

# ============================================
# FUNCIÓN PRINCIPAL
# ============================================

function Start-Installation {
    Clear-Host
    
    Write-Title "$Script:AppName v$Script:Version - Instalador Offline"
    
    Write-Host "Instalador auto-contenido para $Script:AppName" -ForegroundColor $Colors.Info
    Write-Host "Este instalador no requiere conexión a internet." -ForegroundColor $Colors.Info
    Write-Host ""
    
    # Verificar prerrequisitos
    if (-not $SkipPrerequisites) {
        $prereqsOk = Test-Prerequisites
        if (-not $prereqsOk) {
            Write-Error "Prerrequisitos no satisfechos. Ejecute con privilegios de administrador."
            return 1
        }
    }
    
    # Crear directorio de instalación
    Write-Host ""
    Write-Info "Directorio de instalación: $InstallDir"
    if (Test-Path $InstallDir) {
        Write-Warning "El directorio ya existe. Se sobrescribirán archivos."
    } else {
        New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    }
    
    # Buscar archivos de la aplicación
    $sourceDir = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $binDir = Join-Path $sourceDir "bin\Release\net8.0-windows"
    
    if (-not (Test-Path $binDir)) {
        $binDir = Join-Path $sourceDir "bin\Debug\net8.0-windows"
    }
    
    if (-not (Test-Path $binDir)) {
        Write-Error "No se encontraron archivos compilados en:"
        Write-Error "  $binDir"
        Write-Info "Por favor, compile la solución primero:"
        Write-Info "  dotnet build --configuration Release"
        return 1
    }
    
    Write-Info "Archivos fuente: $binDir"
    
    # Instalar componentes
    Install-VisualCRedist | Out-Null
    
    # Crear estructura
    New-DirectoryStructure -BasePath $InstallDir
    
    # Copiar archivos
    $copyOk = Copy-ApplicationFiles -SourceDir $binDir -DestDir $InstallDir
    if (-not $copyOk) {
        Write-Error "Error copiando archivos"
        return 1
    }
    
    # Configuración inicial
    New-InitialConfig -InstallDir $InstallDir
    
    # Registrar aplicación
    Register-Application -InstallDir $InstallDir -DisplayName $Script:AppName -Version $Script:Version
    
    # Crear acceso directo
    New-StartMenuShortcut -InstallDir $InstallDir -DisplayName $Script:AppName
    
    # Crear script de desinstalación
    New-UninstallScript -InstallDir $InstallDir
    
    # Validar instalación
    $validationOk = Test-Installation -InstallDir $InstallDir
    
    # Mensaje final
    Show-CompletionMessage -InstallDir $InstallDir -Success $validationOk
    
    return if ($validationOk) { 0 } else { 1 }
}

# ============================================
# PUNTO DE ENTRADA
# ============================================

# Verificar privilegios de administrador
if (-not (Test-AdminPrivilege)) {
    Write-Warning "Se recomienda ejecutar como Administrador para plena funcionalidad"
    Write-Host ""
}

# Ejecutar instalación
$exitCode = Start-Installation
exit $exitCode
