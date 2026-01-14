# Script para guardar cambios en GitHub rápidamente
$ErrorActionPreference = "Continue"

# 1. Verificar estado
Write-Host "🔍 Verificando estado de Git..." -ForegroundColor Cyan

if (-not (Test-Path ".git")) {
    Write-Host "⚠️ No se detectó repositorio Git. Inicializando..." -ForegroundColor Yellow
    git init
    Write-Host "✅ Repositorio inicializado." -ForegroundColor Green
}

git status

# 2. Añadir cambios
Write-Host "`n➕ Añadiendo todos los cambios..." -ForegroundColor Yellow
git add .

# 3. Commit
$message = Read-Host "`n💬 Ingrese mensaje del commit (Enter para 'Update')"
if ([string]::IsNullOrWhiteSpace($message)) { $message = "Update" }

git commit -m "$message"

# 4. Push
Write-Host "`n⬆️ Subiendo a GitHub..." -ForegroundColor Cyan
git push

Write-Host "`n✅ Cambios guardados exitosamente." -ForegroundColor Green