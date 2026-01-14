Write-Host "🚀 Iniciando Build Release..." -ForegroundColor Cyan

# Publish the application
dotnet publish FinanzasPersonal.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

# Dynamically find the publish directory
$publishDir = Get-ChildItem -Path "bin\Release" -Directory -Recurse | Where-Object { $_.Name -eq 'publish' } | Select-Object -First 1

if ($publishDir) {
    Compress-Archive -Path "$($publishDir.FullName)\*" -DestinationPath "GemKBHarvester_Portable.zip" -Force
    Write-Host "✅ Release listo: GemKBHarvester_Portable.zip" -ForegroundColor Green
} else {
    Write-Host "❌ No se encontró el directorio de publicación. La compilación pudo haber fallado." -ForegroundColor Red
}