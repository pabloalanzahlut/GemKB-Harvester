using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using FinanzasPersonal.Core.Modules;

namespace FinanzasPersonal.Views.Components
{
    public partial class ModuleStatusPanel : UserControl
    {
        private readonly IModuleManager? _moduleManager;

        public ModuleStatusPanel()
        {
            InitializeComponent();
        }

        public void SetModuleManager(IModuleManager moduleManager)
        {
            _moduleManager = moduleManager;
        }

        public async Task RefreshModulesAsync()
        {
            try
            {
                if (_moduleManager == null)
                {
                    ShowError("ModuleManager not initialized");
                    return;
                }

                var healthReport = await _moduleManager.GenerateSystemHealthReportAsync();

                Dispatcher.Invoke(() =>
                {
                    UpdateOverallStatus(healthReport);
                    UpdateModulesList(healthReport);
                    ErrorPanel.Visibility = Visibility.Collapsed;
                });
            }
            catch (Exception ex)
            {
                ShowError($"Failed to refresh modules: {ex.Message}");
                ModuleLogger.Log("ModuleStatusPanel", ex.Message, LogLevel.Error, ex.StackTrace);
            }
        }

        private async void OnRefresh(object sender, RoutedEventArgs e)
        {
            RefreshButton.IsEnabled = false;
            OverallStatusText.Text = "Actualizando...";

            await RefreshModulesAsync();

            RefreshButton.IsEnabled = true;
        }

        private async void OnRestartModule(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string moduleName && _moduleManager != null)
            {
                try
                {
                    button.IsEnabled = false;
                    button.Content = "⟳";

                    await _moduleManager.RestartModuleAsync(moduleName);
                    await RefreshModulesAsync();

                    button.Content = "♻ Reiniciar";
                    button.IsEnabled = true;

                    ModuleLogger.Log("ModuleStatusPanel", $"Module '{moduleName}' restarted successfully", LogLevel.Info);
                }
                catch (Exception ex)
                {
                    button.IsEnabled = true;
                    button.Content = "♻ Reiniciar";

                    MessageBox.Show($"Error al reiniciar módulo '{moduleName}':\n\n{ex.Message}",
                                    "Error de Reinicio",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);

                    ModuleLogger.Log("ModuleStatusPanel", $"Failed to restart '{moduleName}': {ex.Message}", LogLevel.Error, ex.StackTrace);
                }
            }
        }

        private async void OnShowDetails(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string moduleName && _moduleManager != null)
            {
                try
                {
                    var health = await _moduleManager.GetModuleHealthAsync(moduleName);

                    var modules = _moduleManager.GetRegisteredModules();
                    string version = "1.0.0";
                    bool isCritical = false;
                    ModuleErrorInfo lastError = new ModuleErrorInfo();

                    if (modules.TryGetValue(moduleName, out var module))
                    {
                        version = module.ModuleVersion;
                        isCritical = module.IsCritical;
                        lastError = await module.GetLastErrorAsync();
                    }

                    var details = $"📦 Módulo: {moduleName}\n" +
                                  $"📊 Estado: {health.Message}\n" +
                                  $"🕐 Última verificación: {health.LastChecked:yyyy-MM-dd HH:mm:ss}\n\n" +
                                  $"📌 Versión: {version}\n" +
                                  $"⚠️ Crítico: {(isCritical ? "Sí" : "No")}\n\n";

                    if (!string.IsNullOrEmpty(lastError.ErrorMessage) && lastError.ErrorType != "None")
                    {
                        details += $"🔴 ÚLTIMO ERROR:\n" +
                                   $"   Tipo: {lastError.ErrorType}\n" +
                                   $"   Mensaje: {lastError.ErrorMessage}\n" +
                                   $"   Hora: {lastError.ErrorTime:yyyy-MM-dd HH:mm:ss}\n" +
                                   $"   Recuperable: {(lastError.IsRecoverable ? "Sí" : "No")}\n\n";
                    }

                    if (!string.IsNullOrEmpty(health.AdditionalInfo))
                    {
                        details += $"ℹ️ Información adicional:\n{health.AdditionalInfo}\n";
                    }

                    MessageBox.Show(details,
                                    $"Detalles: {moduleName}",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al obtener detalles del módulo '{moduleName}':\n\n{ex.Message}",
                                    "Error",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                }
            }
        }

        private void OnRetry(object sender, RoutedEventArgs e)
        {
            ErrorPanel.Visibility = Visibility.Collapsed;
            Task.Run(async () => await RefreshModulesAsync());
        }

        private void ShowError(string message)
        {
            Dispatcher.Invoke(() =>
            {
                ModulesList.Visibility = Visibility.Collapsed;
                ErrorPanel.Visibility = Visibility.Visible;
            });
        }

        private void UpdateOverallStatus(ModuleHealthReport report)
        {
            OverallStatusText.Text = report.GetSummaryMessage();

            var statusColor = report.UnhealthyModules == 0
                ? "#10b981"
                : "#f59e0b";

            OverallStatusText.Foreground = System.Windows.Media.BrushFromString(statusColor);
        }

        private void UpdateModulesList(ModuleHealthReport report)
        {
            var modulesList = new List<ModuleDisplayInfo>();

            foreach (var kvp in report.ModuleStates)
            {
                var healthInfo = report.ModuleHealthDetails.TryGetValue(kvp.Key, out var health)
                    ? health
                    : new ModuleHealthResult { IsHealthy = false, Message = "Sin información" };

                modulesList.Add(new ModuleDisplayInfo
                {
                    ModuleName = kvp.Key,
                    ModuleVersion = _moduleManager?.GetRegisteredModules()[kvp.Key].ModuleVersion ?? "1.0.0",
                    State = kvp.Value,
                    HealthMessage = health.Message,
                    IsHealthy = health.IsHealthy
                });
            }

            ModulesList.ItemsSource = modulesList.OrderBy(m => m.ModuleName);
        }
    }

    public class ModuleDisplayInfo
    {
        public string ModuleName { get; set; } = "";
        public string ModuleVersion { get; set; } = "1.0.0";
        public ModuleState State { get; set; }
        public string HealthMessage { get; set; } = "";
        public bool IsHealthy { get; set; }
    }

    public static class BrushExtensions
    {
        public static System.Windows.Media.Brush FromString(string color)
        {
            var converter = new System.Windows.Media.BrushConverter();
            return (System.Windows.Media.Brush)converter.ConvertFromString(color);
        }
    }

    public class ModuleStateToStringConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is ModuleState state)
            {
                return state switch
                {
                    ModuleState.Running => "● Operativo",
                    ModuleState.Initializing => "⟳ Inicializando",
                    ModuleState.Warning => "⚠️ Advertencia",
                    ModuleState.Error => "✖ Error",
                    ModuleState.Stopped => "■ Detenido",
                    ModuleState.Disabled => "⊘ Deshabilitado",
                    _ => "◯ Desconocido"
                };
            }
            return "◯";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ModuleStateToColorConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is ModuleState state)
            {
                return state switch
                {
                    ModuleState.Running => "#10b981",
                    ModuleState.Initializing => "#6366f1",
                    ModuleState.Warning => "#f59e0b",
                    ModuleState.Error => "#ef4444",
                    ModuleState.Stopped => "#6b7280",
                    ModuleState.Disabled => "#9ca3af",
                    _ => "#9ca3af"
                };
            }
            return "#9ca3af";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
