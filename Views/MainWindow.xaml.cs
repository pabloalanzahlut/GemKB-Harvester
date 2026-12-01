using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net.Http;
using System.Windows.Media.Animation;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Win32;
using Microsoft.Extensions.Configuration;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.Services;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Validation;
using FinanzasPersonal.Core.ErrorHandling;
using FinanzasPersonal.Core.Infrastructure;
using FinanzasPersonal.Core.Interfaces;
using GemKBHarvester.Core.Prompts;
using OfficeOpenXml;
using System.Windows.Navigation;

namespace FinanzasPersonal.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;
        private readonly FinancialAdvisor _financialAdvisor;
        private readonly IModuleManager _moduleManager;
        private bool _isNavExpanded = false;

        public MainWindow(
            MainWindowViewModel viewModel,
            FinancialAdvisor financialAdvisor,
            IModuleManager moduleManager)
        {
            InitializeComponent();
            
            _viewModel = viewModel;
            _financialAdvisor = financialAdvisor;
            _moduleManager = moduleManager;
            
            DataContext = _viewModel;
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;

            // Subscribe to ViewModel property changes for status updates
            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        }

        private async void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                ModuleLogger.Log("MainWindow", "Initiating safe shutdown...", LogLevel.Info);

                // Wait for pending operations
                await Task.Delay(500);

                // Shutdown all modules
                await _viewModel.ModuleManager.ShutdownAllAsync();

                ModuleLogger.Log("MainWindow", "All modules shut down successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                ModuleLogger.Log("MainWindow",
                    $"Error during shutdown: {ex.Message}",
                    LogLevel.Error,
                    ex.StackTrace);

                // Don't throw exception - allow application to close
            }
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.LastBackupTime))
            {
                Dispatcher.Invoke(() => {
                    BackupStatusText.Text = _viewModel.GetBackupStatusText();
                });
            }
            else if (e.PropertyName == nameof(MainWindowViewModel.ProcessingStatus))
            {
                Dispatcher.Invoke(() => {
                    ProcessingStatusText.Text = _viewModel.ProcessingStatus;
                    LoadingStatusText.Text = string.IsNullOrEmpty(_viewModel.ProcessingStatus)
                        ? "Por favor espere"
                        : _viewModel.ProcessingStatus;
                });
            }
            else if (e.PropertyName == nameof(MainWindowViewModel.IsBusy))
            {
                Dispatcher.Invoke(() => {
                    if (!_viewModel.IsBusy)
                    {
                        ProcessingStatusText.Text = "";
                    }
                });
            }
            else if (e.PropertyName == nameof(MainWindowViewModel.ModuleStatusPanelVisibility))
            {
                Dispatcher.Invoke(() => {
                    if (_viewModel.ModuleStatusPanelVisibility == System.Windows.Visibility.Visible)
                    {
                        _viewModel.SetModuleStatusPanelReference(ModuleStatusPanel);
                        Task.Run(async () => await ModuleStatusPanel.RefreshModulesAsync());
                    }
                });
            }
        }

        private void OnCloseModuleStatusPanel_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.ToggleModuleStatusPanelCommand.Execute(null);
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // F-04: Initialize Toast Manager
                ToastManager.Initialize(ToastArea);
                
                // AI Advisor functionality moved to MVVM-based AdvisorView
                await CheckOllamaStatusAsync();
            }
            catch (Exception ex)
            {
                ErrorHandler.ShowError(ex, "Error de Arranque");
                Application.Current.Shutdown();
            }
        }

        // F-01: Navigation Toggle
        private void ToggleNav_Click(object sender, RoutedEventArgs e)
        {
            _isNavExpanded = !_isNavExpanded;
            
            if (_isNavExpanded)
            {
                // Expand
                SidebarColumn.Width = new GridLength(200);
                CompactLogo.Visibility = Visibility.Collapsed;
                ExpandedLogo.Visibility = Visibility.Visible;
                CompactNav.Visibility = Visibility.Collapsed;
                ExpandedNav.Visibility = Visibility.Visible;
                CompactBottom.Visibility = Visibility.Collapsed;
                ExpandedBottom.Visibility = Visibility.Visible;
                ToggleNavButton.Content = "\xE8A8"; // Collapse icon
                
                // Sync selection states
                SyncNavSelection(BtnDashboardCompact, BtnDashboard);
                SyncNavSelection(BtnTransactionsCompact, BtnTransactions);
                SyncNavSelection(BtnContextCompact, BtnContext);
                SyncNavSelection(BtnAdvisorCompact, BtnAdvisor);
                SyncNavSelection(BtnYouTubeCompact, BtnYouTube);
                SyncNavSelection(BtnTaxCompact, BtnTax);
                SyncNavSelection(BtnStressCompact, BtnStress);
                SyncNavSelection(BtnRiskCompact, BtnRisk);
                SyncNavSelection(BtnAnalyticsCompact, BtnAnalytics);
            }
            else
            {
                // Collapse
                SidebarColumn.Width = new GridLength(60);
                CompactLogo.Visibility = Visibility.Visible;
                ExpandedLogo.Visibility = Visibility.Collapsed;
                CompactNav.Visibility = Visibility.Visible;
                ExpandedNav.Visibility = Visibility.Collapsed;
                CompactBottom.Visibility = Visibility.Visible;
                ExpandedBottom.Visibility = Visibility.Collapsed;
                ToggleNavButton.Content = "\xE8A9"; // Expand icon
                
                // Sync selection states
                SyncNavSelection(BtnDashboard, BtnDashboardCompact);
                SyncNavSelection(BtnTransactions, BtnTransactionsCompact);
                SyncNavSelection(BtnContext, BtnContextCompact);
                SyncNavSelection(BtnAdvisor, BtnAdvisorCompact);
                SyncNavSelection(BtnYouTube, BtnYouTubeCompact);
                SyncNavSelection(BtnTax, BtnTaxCompact);
                SyncNavSelection(BtnStress, BtnStressCompact);
                SyncNavSelection(BtnRisk, BtnRiskCompact);
                SyncNavSelection(BtnAnalytics, BtnAnalyticsCompact);
            }
            
            // Animate the transition
            var widthAnimation = new GridLengthAnimation
            {
                From = _isNavExpanded ? new GridLength(60) : new GridLength(200),
                To = _isNavExpanded ? new GridLength(200) : new GridLength(60),
                Duration = new Duration(TimeSpan.FromMilliseconds(250)),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            SidebarColumn.BeginAnimation(GridLengthAnimation.WidthProperty, widthAnimation);
        }
        
        private void SyncNavSelection(RadioButton source, RadioButton target)
        {
            target.IsChecked = source.IsChecked;
        }

        // ============================================
        // OLLAMA INTEGRATION
        // ============================================
        
        private async Task CheckOllamaStatusAsync()
        {
            var isRunning = await IsOllamaRunningAsync();
            
            // Si no está corriendo, intentar iniciarlo usando la configuración
            if (!isRunning)
            {
                try 
                {
                    var settings = SettingsService.LoadSettings();
                    var ollamaPath = settings.Ai.OllamaPath;
                    
                    if (!string.IsNullOrEmpty(ollamaPath) && File.Exists(ollamaPath))
                    {
                        // AI Advisor functionality moved to MVVM-based AdvisorView
                        bool isApp = ollamaPath.EndsWith("ollama app.exe", StringComparison.OrdinalIgnoreCase);
                        var arguments = ollamaPath.EndsWith("ollama.exe", StringComparison.OrdinalIgnoreCase) ? "serve" : string.Empty;
                        
                        var psi = new System.Diagnostics.ProcessStartInfo(ollamaPath, arguments);
                        // Si es la App GUI, usar ShellExecute para que inicie correctamente en el tray
                        psi.UseShellExecute = isApp; 
                        psi.CreateNoWindow = !isApp;
                        
                        System.Diagnostics.Process.Start(psi);
                        await Task.Delay(3000); // Esperar a que arranque
                        isRunning = await IsOllamaRunningAsync(); // Re-verificar
                    }
                }
                catch { /* Ignorar error de auto-inicio y dejar que el fallback actúe */ }
            }

            if (isRunning)
            {
                // AI Advisor functionality moved to MVVM-based AdvisorView
                StatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                StatusText.Text = "Sistema listo | Ollama: Online";
            }
            else
            {
                // Intento de auto-inicio ya realizado por el servicio, si falla es definitivo por ahora
                // AI Advisor functionality moved to MVVM-based AdvisorView
                StatusIndicator.Fill = new SolidColorBrush(Colors.Yellow);
                StatusText.Text = "Sistema listo | Modo: Base de Conocimiento (Offline)";
                
                // Opcional: Reintentar una vez más después de unos segundos en segundo plano
                _ = Task.Run(async () => {
                    await Task.Delay(5000);
                    await Dispatcher.InvokeAsync(async () => await CheckOllamaStatusAsync());
                });
            }
        }

        private static async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                var response = await client.GetAsync("http://localhost:11434");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private async Task<string> GetOllamaResponseAsync(string prompt)
        {
            if (!await IsOllamaRunningAsync())
            {
                return "⚠️ Ollama no está disponible.\n\n" +
                       "Inicia Ollama y vuelve a intentarlo.";
            }

            try
            {
                var payload = new
                {
                    model = "phi3",
                    prompt = prompt,
                    stream = false
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
                
                // AI Advisor functionality moved to MVVM-based AdvisorView
                
                var response = await client.PostAsync("http://localhost:11434/api/generate", content);
                var result = await response.Content.ReadAsStringAsync();

                var doc = JsonDocument.Parse(result);
                var responseText = doc.RootElement.GetProperty("response").GetString() ?? "Sin respuesta.";
                
                // AI Advisor functionality moved to MVVM-based AdvisorView
                return responseText;
            }
            catch (Exception ex)
            {
                // AI Advisor functionality moved to MVVM-based AdvisorView
                return $"❌ Error: {ex.Message}";
            }
        }

        // ============================================
        // CONTEXT MANAGER
        // ============================================
        
        private void Context_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
        }

        private async void Context_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            try
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                int successCount = 0;

                foreach (var file in files)
                {
                    try
                    {
                        // Validación Robusta de Archivos
                        var validation = FileValidator.ValidateFile(file);
                        if (!validation.IsValid)
                        {
                            // AI Advisor functionality moved to MVVM-based AdvisorView
                            continue;
                        }

                        var ext = Path.GetExtension(file).ToLower();

                        var contextFile = new ContextFile
                        {
                            FileName = Path.GetFileName(file),
                            FilePath = file,
                            FileType = ext,
                            ExtractedText = ext == ".txt" ? await File.ReadAllTextAsync(file) : "[Binary file]",
                            Checksum = "SHA256_" + Guid.NewGuid().ToString("N").Substring(0, 16),
                            AddedDate = DateTime.Now
                        };

                        await _dataService.AddContextFileAsync(contextFile);
                        successCount++;
                        // AI Advisor functionality moved to MVVM-based AdvisorView
                    }
                    catch (Exception ex)
                    {
                        ErrorHandler.HandleFileProcessingError(ex, Path.GetFileName(file));
                    }
                }

                ShowToast($"✅ {successCount} archivo(s) procesado(s)", "Success");

                if (DataContext is MainWindowViewModel vm)
                {
                    await vm.LoadContextFilesAsync();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.ShowError(ex, "Error Procesando Archivos");
            }
        }

        // ============================================
        // AI ADVISOR - MOVED TO MVVM (AdvisorView)
        // ============================================
        // Note: AI Advisor functionality has been moved to the MVVM-based AdvisorView.
        // The following methods were removed as they referenced UI controls not in XAML:
        // - Analyze_Click (referenced AdvisorInput, DomainSelector, ChatScroll, ChatHistoryPanel)
        // - AddChatBubble (referenced ChatHistoryPanel)
        // Please use the AdvisorView user control for AI Advisor functionality.

        // ============================================
        // EXCEL IMPORT IMPLEMENTATION
        // ============================================
        
        private async void OnImportExcelClicked(object sender, RoutedEventArgs e)
        {
            var fileDialog = new OpenFileDialog();
            fileDialog.Filter = "Excel Files|*.xlsx;*.xls";

            if (fileDialog.ShowDialog() == true)
            {
                try
                {
                    ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                    
                    using var package = new ExcelPackage(new FileInfo(fileDialog.FileName));
                    
                    // Procesar hoja "Gastos"
                    if (package.Workbook.Worksheets["Gastos"] is ExcelWorksheet gastosSheet)
                    {
                        await ParseExpensesSheetAsync(gastosSheet);
                    }

                    // Procesar hoja "Ingresos"
                    if (package.Workbook.Worksheets["Ingresos"] is ExcelWorksheet ingresosSheet)
                    {
                        await ParseIncomeSheetAsync(ingresosSheet);
                    }

                    MessageBox.Show("✅ Importación completada con éxito.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Recargar estadísticas
                    if (_viewModel is MainWindowViewModel vm)
                        await vm.DashboardVM.LoadDataAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Error al procesar el Excel:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task ParseExpensesSheetAsync(ExcelWorksheet sheet)
        {
            var startRow = 6;
            var monthStartCol = 3; // Enero
            var monthEndCol = 14;  // Diciembre

            for (int row = startRow; row <= sheet.Dimension?.End.Row; row++)
            {
                var mainCategory = sheet.Cells[row, 1].Text.Trim();
                if (string.IsNullOrWhiteSpace(mainCategory) || mainCategory.Contains("Total")) continue;

                var subCategory = sheet.Cells[row, 2].Text.Trim();
                if (string.IsNullOrWhiteSpace(subCategory)) continue;

                for (int col = monthStartCol; col <= monthEndCol; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(cellValue) || cellValue == "0.00[$ €]") continue;

                    var amountStr = cellValue.Replace("[$ €]", "").Trim();
                    if (!decimal.TryParse(amountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount == 0) 
                        continue;

                    var monthIndex = col - monthStartCol;
                    var year = DetectYearFromHeader(sheet, col);

                    var transaction = new Transaction
                    {
                        Date = new DateTime(year, monthIndex + 1, 1),
                        Description = $"Gasto: {subCategory}",
                        Category = CleanCategoryName(mainCategory),
                        Amount = -Math.Abs(amount)
                    };

                    await _dataService.AddTransactionAsync(transaction);
                }
            }
        }

        private async Task ParseIncomeSheetAsync(ExcelWorksheet sheet)
        {
            var startRow = 6;
            var monthStartCol = 4; // Enero en Ingresos
            var monthEndCol = 15;  // Diciembre

            for (int row = startRow; row <= sheet.Dimension?.End.Row; row++)
            {
                var mainCategory = sheet.Cells[row, 1].Text.Trim();
                if (string.IsNullOrWhiteSpace(mainCategory) || mainCategory.Contains("Total")) continue;

                var subCategory = sheet.Cells[row, 2].Text.Trim();
                if (string.IsNullOrWhiteSpace(subCategory)) continue;

                for (int col = monthStartCol; col <= monthEndCol; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(cellValue) || cellValue == "0.00[$ €]") continue;

                    var amountStr = cellValue.Replace("[$ €]", "").Trim();
                    if (!decimal.TryParse(amountStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount) || amount == 0) 
                        continue;

                    var monthIndex = col - monthStartCol;
                    var year = DetectYearFromHeader(sheet, col);

                    var transaction = new Transaction
                    {
                        Date = new DateTime(year, monthIndex + 1, 1),
                        Description = $"Ingreso: {subCategory}",
                        Category = CleanCategoryName(mainCategory),
                        Amount = Math.Abs(amount)
                    };

                    await _dataService.AddTransactionAsync(transaction);
                }
            }
        }

        private int DetectYearFromHeader(ExcelWorksheet sheet, int monthColumn)
        {
            var header = sheet.Cells[3, monthColumn].Text.Trim();
            if (header.Contains(" "))
            {
                var parts = header.Split(' ');
                if (int.TryParse(parts[^1], out var year)) return year;
            }
            return DateTime.Now.Year;
        }

        private string CleanCategoryName(string raw)
        {
            return System.Text.RegularExpressions.Regex.Replace(raw, @"^[\p{So}\p{Sk}]+|\s*\(.*\)$", "").Trim();
        }

        // ============================================
        // UTILITIES
        // ============================================
        
        // Note: AddLogEntry method removed as it referenced the non-existent ActivityLog panel.
        // Logging functionality should be implemented via MVVM or a dedicated logging service.

        private void HealthCheck_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.HealthCheckCommand.Execute(null);
                return;
            }
            var message = "🔍 HEALTH CHECK\n\n";
            message += $"✅ Sistema operativo: {Environment.OSVersion}\n";
            message += $"✅ .NET Runtime: {Environment.Version}\n";
            message += $"✅ Ollama: {(IsOllamaRunningAsync().Result ? "Online" : "Offline")}\n";

            MessageBox.Show(message, "Health Check", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // F-04: Enhanced Toast Notifications using ToastManager
        private void ShowToast(string message, string type = "Info")
        {
            ToastNotification.ToastType toastType = type switch
            {
                "Success" => ToastNotification.ToastType.Success,
                "Error" => ToastNotification.ToastType.Error,
                "Warning" => ToastNotification.ToastType.Warning,
                _ => ToastNotification.ToastType.Info
            };
            
            string title = type switch
            {
                "Success" => "Éxito",
                "Error" => "Error",
                "Warning" => "Advertencia",
                _ => "Información"
            };
            
            // Use ToastManager for proper stacking (max 3) and 3s auto-close
            ToastManager.ShowToast(title, message, toastType, 3);
        }
    }
    
    // F-01: GridLength Animation Helper
    public class GridLengthAnimation : AnimationTimeline
    {
        public static readonly DependencyProperty FromProperty = DependencyProperty.Register(
            "From", typeof(GridLength), typeof(GridLengthAnimation));
        
        public static readonly DependencyProperty ToProperty = DependencyProperty.Register(
            "To", typeof(GridLength), typeof(GridLengthAnimation));
        
        public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
            "EasingFunction", typeof(IEasingFunction), typeof(GridLengthAnimation));

        public GridLength From
        {
            get => (GridLength)GetValue(FromProperty);
            set => SetValue(FromProperty, value);
        }

        public GridLength To
        {
            get => (GridLength)GetValue(ToProperty);
            set => SetValue(ToProperty, value);
        }

        public IEasingFunction EasingFunction
        {
            get => (IEasingFunction)GetValue(EasingFunctionProperty);
            set => SetValue(EasingFunctionProperty, value);
        }

        public override Type TargetPropertyType => typeof(GridLength);

        protected override Freezable CreateInstanceCore()
        {
            return new GridLengthAnimation();
        }

        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            if (animationClock.CurrentProgress == null) return From;
            
            double progress = EasingFunction?.Ease(animationClock.CurrentProgress.Value) ?? animationClock.CurrentProgress.Value;
            double fromVal = From.Value;
            double toVal = To.Value;
            
            return new GridLength(fromVal + (toVal - fromVal) * progress, GridUnitType.Pixel);
        }
    }
}
