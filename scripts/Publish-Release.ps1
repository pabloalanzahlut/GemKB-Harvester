# Script de Publicación de Release - Finanzas Personal AI
$ErrorActionPreference = "Stop"
$version = "v2.1.0"
$message = "Release $version: Enterprise Local Update"

Write-Host "🚀 Iniciando Publicación de Release $version..." -ForegroundColor Cyan

# 1. Verificar estado de Git
$gitStatus = git status --porcelain
if ($gitStatus) {
    Write-Host "⚠️ Hay cambios pendientes por commitear:" -ForegroundColor Yellow
    Write-Host $gitStatus
    $confirm = Read-Host "¿Desea commitear estos cambios antes de taggear? (S/N)"
    if ($confirm -eq 'S') {
        git add .
        git commit -m "chore: prepare for release $version"
        Write-Host "✅ Cambios guardados." -ForegroundColor Green
    } else {
        Write-Host "❌ Proceso abortado. Limpie el directorio de trabajo." -ForegroundColor Red
        exit
    }
}

# 2. Crear Tag
if (git tag -l $version) {
    Write-Host "⚠️ El tag $version ya existe." -ForegroundColor Yellow
    $overwrite = Read-Host "¿Sobrescribir tag? (S/N)"
    if ($overwrite -eq 'S') {
        git tag -d $version
        git push origin :refs/tags/$version
        Write-Host "Tag anterior eliminado." -ForegroundColor Gray
    } else {
        exit
    }
}

git tag -a $version -m "$message"
Write-Host "✅ Tag $version creado localmente." -ForegroundColor Green

# 3. Push
Write-Host "📤 Subiendo a repositorio remoto..." -ForegroundColor Cyan
git push origin main
git push origin $version

Write-Host "`n🎉 Release $version publicado exitosamente en Git!" -ForegroundColor Green
Write-Host "   Ahora puedes generar los binarios con 'Scripts\Build-Release.ps1'" -ForegroundColor Gray