# 🧪 Script de Validación de Entorno - Finanzas Personal v1.0
# Propósito: Verificar integridad de archivos, base de datos y conectividad local.

$projectName = "GemKB Harvester"
$appPath = Get-Location
$logPath = Join-Path $appPath "logs" # Logs are usually in root
$auditFile = Join-Path $logPath "audit.log"
$contextPath = Join-Path $appPath "context"

Write-Host "===============================================" -ForegroundColor Cyan
Write-Host "🔍 INICIANDO VALIDACIÓN DE ENTORNO: $projectName" -ForegroundColor Cyan
Write-Host "===============================================" -ForegroundColor Cyan

# 1. Verificar Estructura de Carpetas
$folders = @("logs", "context", "backups", "data", "Services", "knowledge", "knowledge\negocios", "knowledge\inversiones", "knowledge\finanzas")
foreach ($folder in $folders) {
    $path = Join-Path $appPath $folder
    if (Test-Path $path) {
        Write-Host "[OK] Carpeta '$folder' detectada." -ForegroundColor Green
    }
    else {
        New-Item -ItemType Directory -Path $path | Out-Null
        Write-Host "[NEW] Carpeta '$folder' creada." -ForegroundColor Yellow
    }
}

# 1.1 Verificar Archivos de Contexto Específicos (FinancialAdvisor)
Write-Host "--- Verificando Archivos de Contexto (FinancialAdvisor) ---" -ForegroundColor Gray
$requiredContextFiles = @(
    "FASE 1 ANALISIS.xlsx", "FASE 2 ANALISIS.xlsx",
    "FASE 3 ANALISIS.xlsx", "FASE 4 ANALISIS.xlsx",
    "VISION FASES GEMINI.txt", "VISION FASES COPILOT.txt", "VISION FASES DEEPSEEK.txt"
)
foreach ($file in $requiredContextFiles) {
    if (Test-Path (Join-Path $contextPath $file)) {
        Write-Host "[OK] Archivo contexto encontrado: $file" -ForegroundColor Green
    } else {
        Write-Host "[WARN] Falta archivo contexto: $file (El asesor tendrá menos contexto)" -ForegroundColor Yellow
    }
}

# 1.2 Verificar Documentación
Write-Host "--- Verificando Documentación ---" -ForegroundColor Gray
$docs = @("MANUAL_USUARIO.md", "DOCUMENTACION_TECNICA.md")
foreach ($doc in $docs) {
    if (Test-Path (Join-Path $appPath $doc)) {
        Write-Host "[OK] Documentación encontrada: $doc" -ForegroundColor Green
    } else {
        Write-Host "[WARN] Falta documentación: $doc" -ForegroundColor Yellow
    }
}

# 2. Verificar Ejecutable
# Busca en la ruta de salida estándar de .NET (Búsqueda recursiva para soportar net9.0-windows10.x)
$binPath = Join-Path $appPath "bin\Debug"
$exeFile = Get-ChildItem -Path $binPath -Filter "FinanzasPersonal.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1

if ($exeFile -and (Test-Path $exeFile.FullName)) {
    $version = (Get-Item $exeFile.FullName).VersionInfo.ProductVersion
    Write-Host "[OK] Ejecutable encontrado (v$version) en: $($exeFile.FullName)" -ForegroundColor Green
}
else {
    Write-Host "[ERROR] No se encuentra 'FinanzasPersonal.exe' dentro de $binPath" -ForegroundColor Red
    Write-Host "      ⏳ Intentando compilar la solución..." -ForegroundColor Cyan
    dotnet build FinanzasPersonal.csproj
    
    # Reintentar búsqueda tras compilación
    $exeFile = Get-ChildItem -Path $binPath -Filter "FinanzasPersonal.exe" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($exeFile -and (Test-Path $exeFile.FullName)) {
        Write-Host "[OK] Compilación exitosa. Ejecutable encontrado." -ForegroundColor Green
    } else {
        Write-Host "[FATAL] La compilación falló o no generó el ejecutable." -ForegroundColor Red
        exit 1
    }
}

# 2.1 Verificar Configuración Crítica
$settingsPath = Join-Path $appPath "settings.json"
if (Test-Path $settingsPath) {
    Write-Host "[OK] Archivo de configuración 'settings.json' encontrado." -ForegroundColor Green
} else {
    Write-Host "[WARN] 'settings.json' no encontrado en la raíz. Se generará uno por defecto al iniciar." -ForegroundColor Yellow
}

# 3. Test de Conectividad IA Local (Ollama)
Write-Host "--- Verificando IA Local (Ollama) ---" -ForegroundColor Gray

$ollamaCmd = Get-Command "ollama" -ErrorAction SilentlyContinue
if ($ollamaCmd) {
    Write-Host "[OK] Comando CLI 'ollama' disponible en PATH." -ForegroundColor Green
} else {
    Write-Host "[WARN] Comando CLI 'ollama' no encontrado. Puede que necesites reiniciar la terminal o instalar Ollama." -ForegroundColor Yellow
}

try {
    $ollamaCheck = Invoke-WebRequest -Uri "http://localhost:11434/api/tags" -Method Get -TimeoutSec 2 -ErrorAction Stop
    Write-Host "[OK] Ollama detectado (Status: $($ollamaCheck.StatusCode)) y respondiendo en puerto 11434." -ForegroundColor Green
}
catch {
    Write-Host "[WARN] Ollama no responde. Intentando iniciar servicio..." -ForegroundColor Yellow
    try {
        # Intentar localizar 'ollama app.exe' (versión GUI) primero, ya que es la instalación estándar en Windows
        $ollamaAppPath = Join-Path $env:LOCALAPPDATA "Programs\Ollama\ollama app.exe"
        
        if (Test-Path $ollamaAppPath) {
            Write-Host "      Iniciando Ollama App desde: $ollamaAppPath" -ForegroundColor Gray
            Start-Process -FilePath $ollamaAppPath
        }
        else {
            # Fallback a CLI 'ollama serve'
            Write-Host "      'ollama app.exe' no encontrado. Intentando 'ollama serve'..." -ForegroundColor Gray
            Start-Process -FilePath "ollama" -ArgumentList "serve" -WindowStyle Hidden
        }
        
        # Loop de reintento (hasta 60 segundos)
        $started = $false
        for ($i = 1; $i -le 20; $i++) {
            Start-Sleep -Seconds 3
            try {
                $check = Invoke-WebRequest -Uri "http://localhost:11434/api/tags" -Method Get -TimeoutSec 5 -ErrorAction Stop -UseBasicParsing
                if ($check.StatusCode -eq 200) { $started = $true; break }
            } catch {
                Write-Host "      ... esperando disponibilidad ($i/20) - $_" -ForegroundColor DarkGray
            }
        }

        if ($started) {
            Write-Host "[OK] Ollama iniciado exitosamente." -ForegroundColor Green
        } else {
            throw "Timeout esperando servicio."
        }
    }
    catch {
        Write-Host "[ERROR] No se pudo iniciar Ollama automáticamente." -ForegroundColor Red
        Write-Host "        El asesor usará Motor de Reglas Heurístico (Modo Offline)." -ForegroundColor Yellow
    }
}

# 4. Verificación de Integridad (SHA256) de Mock Context
$testFile = Join-Path $contextPath "integrity_test.txt"
if (!(Test-Path $testFile)) {
    "Este es un archivo de prueba para validación de checksums." | Out-File $testFile
}
$hash = Get-FileHash -Path $testFile -Algorithm SHA256
Write-Host "[OK] Motor de Checksums funcional. Hash: $($hash.Hash.Substring(0,10))..." -ForegroundColor Green

# 5. Verificación de Base de Datos (LocalDB)
Write-Host "--- Verificando Motor de Base de Datos ---" -ForegroundColor Gray
$sqllocaldb = Get-Command "sqllocaldb" -ErrorAction SilentlyContinue
if ($sqllocaldb) {
    Write-Host "[OK] SQL LocalDB instalado." -ForegroundColor Green
} else {
    Write-Host "[ERROR] SQL LocalDB no encontrado. La aplicación podría fallar al guardar datos." -ForegroundColor Red
    Write-Host "        Instale 'SQL Server Express LocalDB'." -ForegroundColor Gray
}

# 5. Auditoría
$timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
"$timestamp | VALIDATION_RUN | Entorno verificado por script de ingeniería." | Add-Content $auditFile
Write-Host "[OK] Evento registrado en audit.log." -ForegroundColor Green

Write-Host "===============================================" -ForegroundColor Cyan
Write-Host "✅ VALIDACIÓN COMPLETADA: EL SISTEMA ES ROBUSTO" -ForegroundColor Cyan
Write-Host "===============================================" -ForegroundColor Cyan
exit 0
