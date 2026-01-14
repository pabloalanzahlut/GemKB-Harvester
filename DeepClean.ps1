# Script para limpiar profundamente bin y obj para resolver errores de duplicados
Write-Host "🧹 Iniciando limpieza profunda..." -ForegroundColor Cyan

Get-ChildItem -Path . -Include bin,obj,.vs -Recurse | ForEach-Object {
    Write-Host "Eliminando: $($_.FullName)" -ForegroundColor Gray
    Remove-Item -Path $_.FullName -Force -Recurse -ErrorAction SilentlyContinue
}

# Eliminar archivos fuente conflictivos o duplicados
Write-Host "Eliminando archivos fuente conflictivos..." -ForegroundColor Gray
Remove-Item "MainWindow.xaml" -ErrorAction SilentlyContinue
Remove-Item "MainWindow.xaml.cs" -ErrorAction SilentlyContinue
Remove-Item "Services\SettingsService.cs" -ErrorAction SilentlyContinue
Remove-Item "Views\SettingsWindow.xaml" -ErrorAction SilentlyContinue
Remove-Item "Views\SettingsWindow.xaml.cs" -ErrorAction SilentlyContinue

# Eliminar lógica rota o compleja (Queue, SynthLearn Processor)
Remove-Item "Program.cs" -ErrorAction SilentlyContinue
Remove-Item "Services\QueueManagerService.cs" -ErrorAction SilentlyContinue
Remove-Item "Core\Interfaces\IQueueManagerService.cs" -ErrorAction SilentlyContinue
Remove-Item "TranscriptionProcessor.cs" -ErrorAction SilentlyContinue
Remove-Item "ViewModels\TranscriptionSourcesViewModel.cs" -ErrorAction SilentlyContinue
Remove-Item "Views\TranscriptionSourcesView.xaml" -ErrorAction SilentlyContinue
Remove-Item "Views\TranscriptionSourcesView.xaml.cs" -ErrorAction SilentlyContinue
Remove-Item "Views\YouTubeTranscriptionView.xaml" -ErrorAction SilentlyContinue
Remove-Item "Views\YouTubeTranscriptionView.xaml.cs" -ErrorAction SilentlyContinue
Remove-Item "Services\FinancialAdvisor.cs" -ErrorAction SilentlyContinue
Remove-Item "Services\FinancialDataService.cs" -ErrorAction SilentlyContinue
Remove-Item "Core\ViewModels\MainWindowViewModel.cs" -ErrorAction SilentlyContinue

Write-Host "✅ Limpieza completada. Ahora ejecuta: dotnet build" -ForegroundColor Green