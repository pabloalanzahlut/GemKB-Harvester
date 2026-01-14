param (
    [string]$Url,
    [string]$OutputDir
)

# Configuración
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

function Get-VideoId {
    param([string]$Link)
    if ($Link -match "(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})") {
        return $matches[1]
    }
    return $null
}

$videoId = Get-VideoId -Link $Url
if (-not $videoId) {
    Write-Error "URL inválida"
    exit 1
}

$outputFileBase = Join-Path $OutputDir $videoId

# 1. Intentar descargar subtítulos (manuales > automáticos)
# --write-sub: subtítulos manuales
# --write-auto-sub: subtítulos generados
# --sub-lang: idiomas preferidos (es, en)
# --skip-download: no descargar video
try {
    $process = Start-Process -FilePath "yt-dlp" -ArgumentList `
        "--write-sub", "--write-auto-sub", `
        "--sub-lang", "es,en", `
        "--sub-format", "vtt", `
        "--skip-download", `
        "--output", "$outputFileBase", `
        "$Url" -NoNewWindow -PassThru -Wait

    if ($process.ExitCode -ne 0) {
        throw "yt-dlp falló con código $($process.ExitCode)"
    }
}
catch {
    Write-Error "Error ejecutando yt-dlp: $_"
    exit 1
}

# 2. Buscar el archivo .vtt generado
$vttFile = Get-ChildItem -Path $OutputDir -Filter "$videoId*.vtt" | Select-Object -First 1

if (-not $vttFile) {
    Write-Error "No se encontraron subtítulos para este video."
    exit 1
}

# 3. Limpiar VTT a Texto Plano (Simple)
$content = Get-Content $vttFile.FullName
$cleanText = $content | Where-Object { 
    $_ -notmatch "^WEBVTT" -and 
    $_ -notmatch "^\d{2}:\d{2}" -and 
    $_ -notmatch "^\s*$" 
} | ForEach-Object { $_ -replace "<[^>]+>", "" } # Remover tags

$finalText = $cleanText -join " "

# 4. Salida
Write-Output $finalText

# Limpieza
Remove-Item $vttFile.FullName -ErrorAction SilentlyContinue