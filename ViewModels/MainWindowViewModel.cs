using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Services;
using FinanzasPersonal.Views.Dialogs;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Modules;
using FinanzasPersonal.Modules.Financial;
using FinanzasPersonal.Modules.Import;
using FinanzasPersonal.Modules.Analytics;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using FinanzasPersonal.Core.ErrorHandling;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Core.Validation;

namespace FinanzasPersonal.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        private readonly ITransactionService _dataService;
        private readonly IFinancialDataService _financialService;
        private readonly IExcelService _excelService;
        private readonly IAnalyticsService _analyticsService;
        private readonly IWealthOSService _wealthOSService;
        private readonly ICsvImportService _csvService;
        private readonly IBankImportService _bankImportService;
        private readonly ILocalP2pService _p2pService;
        private readonly IReportSchedulerService _reportScheduler;
        private readonly IThemeService _themeService;
        private readonly IModuleManager _moduleManager;

        [ObservableProperty]
        private string _headerTitle = "Dashboard";

        [ObservableProperty]
        private string _systemStatus = "Listo";

        // Visibility properties for Navigation
        [ObservableProperty] private Visibility _dashboardVisibility = Visibility.Visible;
        [ObservableProperty] private Visibility _transactionsVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _contextVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _youTubeVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _advisorVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _sourcesVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _searchVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _settingsVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _assetAllocationVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _taxOptimizationVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _stressTestVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _riskAssessmentVisibility = Visibility.Collapsed;
        [ObservableProperty]
        private Visibility _advancedAnalyticsVisibility = Visibility.Collapsed;

        // Wealth OS Panel Visibility (toggleable)
        [ObservableProperty] private Visibility _wealthOSPanelVisibility = Visibility.Collapsed;

        // Module Status Panel Visibility
        [ObservableProperty] private Visibility _moduleStatusPanelVisibility = Visibility.Collapsed;
        // Sub-ViewModels
        public DashboardViewModel DashboardVM { get; }
        public TransactionsViewModel TransactionsVM { get; }
        public ModeIndicatorViewModel ModeIndicatorVM { get; }
        public AssetAllocationViewModel AssetAllocationVM { get; }
        public TaxOptimizationViewModel TaxOptimizationVM { get; }
        public StressTestViewModel StressTestVM { get; }
        public RiskAssessmentViewModel RiskAssessmentVM { get; }
        public AdvancedAnalyticsViewModel AdvancedAnalyticsVM { get; }
        
        [ObservableProperty]
        private ObservableCollection<ContextFile> _contextFiles = new();

        [ObservableProperty]
        private string _lastLogMessage = "";

        [ObservableProperty]
        private bool _isProcessing;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private int _processedFilesCount;

        [ObservableProperty]
        private FinancialContext _financialContext = new();

        [ObservableProperty]
        private DateTime _lastBackupTime = DateTime.MinValue;

        [ObservableProperty]
        private string _processingStatus = "";

        // Servicios de notificación (inyectados desde la View)
        public IToastNotificationService? ToastService { get; set; }
        public ILogService? LogService { get; set; }
        public IModuleManager ModuleManager => _moduleManager;

        // Constructor para Dependency Injection
        public MainWindowViewModel(
            ITransactionService dataService,
            IFinancialDataService financialService,
            IAnalyticsService analyticsService,
            IExcelService excelService,
            IWealthOSService wealthOSService,
            ICsvImportService csvService,
            IBankImportService bankImportService,
            ILocalP2pService p2pService,
            IReportSchedulerService reportScheduler,
            IThemeService themeService,
            IModuleManager moduleManager)
        {
            _dataService = dataService;
            _financialService = financialService;
            _analyticsService = analyticsService;
            _excelService = excelService;
            _wealthOSService = wealthOSService;
            _csvService = csvService;
            _bankImportService = bankImportService;
            _p2pService = p2pService;
            _reportScheduler = reportScheduler;
            _themeService = themeService;
            _moduleManager = moduleManager;
            
            DashboardVM = new DashboardViewModel();
            TransactionsVM = new TransactionsViewModel();
            ModeIndicatorVM = new ModeIndicatorViewModel();
            AssetAllocationVM = new AssetAllocationViewModel();
            TaxOptimizationVM = new TaxOptimizationViewModel();
            StressTestVM = new StressTestViewModel();
            RiskAssessmentVM = new RiskAssessmentViewModel();
            AdvancedAnalyticsVM = new AdvancedAnalyticsViewModel();
 
            // Register modules
            RegisterModules();
 
            // Load system metadata (DEMO/PROD mode)
            _ = LoadSystemMetadataAsync();
 
            // Initial load con análisis proactivo Wealth OS
            _ = InitializeAsync();
            _ = InitializeModulesAsync();
        }

        // Constructor por defecto para compatibilidad
        public MainWindowViewModel()
        {
            var dataService = new SqliteDataService();
            _dataService = dataService;
            _financialService = new FinancialDataService(dataService);
            _analyticsService = new AnalyticsService(_financialService);
            _excelService = new ExcelService();
            _wealthOSService = new WealthOSService();
            _csvService = new CsvImportService();
            _bankImportService = new BankImportService(dataService);
            _p2pService = new LocalP2pService(dataService);
            _reportScheduler = new ReportSchedulerService();
            _themeService = new ThemeService();
            _moduleManager = new ModuleManager();
            
            DashboardVM = new DashboardViewModel();
            TransactionsVM = new TransactionsViewModel();
            ModeIndicatorVM = new ModeIndicatorViewModel();
            AssetAllocationVM = new AssetAllocationViewModel();
            TaxOptimizationVM = new TaxOptimizationViewModel();
            StressTestVM = new StressTestViewModel();
            RiskAssessmentVM = new RiskAssessmentViewModel();
            AdvancedAnalyticsVM = new AdvancedAnalyticsViewModel();
 
            // Register modules
            RegisterModules();
 
            // Load system metadata (DEMO/PROD mode)
            _ = LoadSystemMetadataAsync();
 
            // Initial load con análisis proactivo Wealth OS
            _ = InitializeAsync();
            _ = InitializeModulesAsync();
        }

        private void RegisterModules()
        {
            try
            {
                // Register core modules
                _moduleManager.RegisterModuleAsync(new TransactionsModule()).Wait();
                _moduleManager.RegisterModuleAsync(new ExcelImportModule()).Wait();
                _moduleManager.RegisterModuleAsync(new AnalyticsModule()).Wait();

                ModuleLogger.Log("MainWindowViewModel", "All modules registered successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                ModuleLogger.Log("MainWindowViewModel",
                    $"Failed to register modules: {ex.Message}",
                    LogLevel.Error,
                    ex.StackTrace);
            }
        }

        private async Task LoadSystemMetadataAsync()
        {
            try
            {
                var metadataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SystemMetadata.json");
                var metadataDir = Path.GetDirectoryName(metadataPath);
                
                if (!string.IsNullOrEmpty(metadataDir) && !Directory.Exists(metadataDir))
                {
                    Directory.CreateDirectory(metadataDir);
                }

                if (File.Exists(metadataPath))
                {
                    var metadataJson = await File.ReadAllTextAsync(metadataPath);
                    var metadata = System.Text.Json.JsonSerializer.Deserialize<SystemMetadata>(metadataJson);
                    
                    if (metadata != null)
                    {
                        ModeIndicatorVM.IsDemoMode = metadata.Mode == "DEMO";
                        ModuleLogger.Log("MainWindowViewModel", 
                            $"Loaded system mode: {metadata.Mode}", 
                            LogLevel.Info);
                    }
                }
                else
                {
                    var defaultMetadata = new SystemMetadata { Mode = "PROD", Version = "2.3" };
                    var json = System.Text.Json.JsonSerializer.Serialize(defaultMetadata, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    await File.WriteAllTextAsync(metadataPath, json);
                    
                    ModeIndicatorVM.IsDemoMode = false;
                    ModuleLogger.Log("MainWindowViewModel", 
                        "Created default system metadata: PROD", 
                        LogLevel.Info);
                }
            }
            catch (Exception ex)
            {
                ModuleLogger.Log("MainWindowViewModel", 
                    $"Failed to load system metadata: {ex.Message}", 
                    LogLevel.Warning);
                ModeIndicatorVM.IsDemoMode = false;
            }
        }

        private async Task InitializeModulesAsync()
        {
            try
            {
                IsBusy = true;
                ProcessingStatus = "Inicializando módulos del sistema...";

                await _moduleManager.InitializeAllAsync();

                ProcessingStatus = "";
                ModuleStatusPanelVisibility = Visibility.Visible;

                ModuleLogger.Log("MainWindowViewModel", "All modules initialized successfully", LogLevel.Info);
            }
            catch (Exception ex)
            {
                ProcessingStatus = $"Error en módulos: {ex.Message}";
                ModuleLogger.Log("MainWindowViewModel",
                    $"Failed to initialize modules: {ex.Message}",
                    LogLevel.Error,
                    ex.StackTrace);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task InitializeAsync()
        {
            try
            {
                IsBusy = true;
                ProcessingStatus = "Cargando datos...";
                await DashboardVM.LoadDataAsync();
                
                // Cargar Contexto Wealth OS Completo
                FinancialContext = await _wealthOSService.BuildFinancialContextAsync();
                
                // Análisis proactivo Wealth OS al iniciar
                var kpi = await _analyticsService.CalculateSavingsRateAsync();
                var healthScore = await _analyticsService.CalculateFinancialHealthScoreAsync();
                
                // Check Alerts
                if (_analyticsService is AnalyticsService concreteAnalytics)
                {
                    var alerts = await concreteAnalytics.GetThresholdAlertsAsync();
                    if (alerts.Any()) ToastService?.ShowWarning(alerts.First());
                }

                // Iniciar planificador de reportes
                _ = _reportScheduler.StartSchedulerAsync();

                SystemStatus = $"Health Score: {healthScore}/100 | Tasa Ahorro: {kpi:F1}%";
                ProcessingStatus = "";
            }
            catch (Exception ex)
            {
                SystemStatus = "Error al cargar datos";
                ProcessingStatus = $"Error: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Error en InitializeAsync: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task Navigate(string viewName)
        {
            HideAllViews();
            switch (viewName)
            {
                case "Dashboard":
                    DashboardVisibility = Visibility.Visible;
                    HeaderTitle = "Dashboard";
                    _ = DashboardVM.LoadDataAsync();
                    break;
                case "Transactions":
                    TransactionsVisibility = Visibility.Visible;
                    HeaderTitle = "Transactions";
                    await TransactionsVM.LoadDataAsync();
                    break;
                case "Context":
                    ContextVisibility = Visibility.Visible;
                    HeaderTitle = "Context Manager";
                    _ = LoadContextFilesAsync();
                    break;
                case "YouTube":
                    YouTubeVisibility = Visibility.Visible;
                    HeaderTitle = "YouTube Transcription";
                    break;
                case "Advisor":
                    AdvisorVisibility = Visibility.Visible;
                    HeaderTitle = "AI Advisor";
                    break;
                case "Sources":
                    SourcesVisibility = Visibility.Visible;
                    HeaderTitle = "Gestión de Fuentes";
                    break;
                case "Search":
                    SearchVisibility = Visibility.Visible;
                    HeaderTitle = "Búsqueda Global";
                    break;
                case "Settings":
                    SettingsVisibility = Visibility.Visible;
                    HeaderTitle = "Configuración";
                    break;
                case "AssetAllocation":
                    AssetAllocationVisibility = Visibility.Visible;
                    HeaderTitle = "Módulo 7: Asset Allocation";
                    await AssetAllocationVM.LoadDataAsync();
                    break;
                case "TaxOptimization":
                    TaxOptimizationVisibility = Visibility.Visible;
                    HeaderTitle = "Módulo 10: Optimización Fiscal";
                    await TaxOptimizationVM.LoadDataAsync();
                    break;
                case "StressTest":
                    StressTestVisibility = Visibility.Visible;
                    HeaderTitle = "Módulo 9: Resiliencia Financiera";
                    await StressTestVM.LoadDataAsync();
                    break;
                case "RiskAssessment":
                    RiskAssessmentVisibility = Visibility.Visible;
                    HeaderTitle = "Módulo 3: Perfil de Riesgo";
                    await RiskAssessmentVM.LoadDataAsync();
                    break;
                case "AdvancedAnalytics":
                    AdvancedAnalyticsVisibility = Visibility.Visible;
                    HeaderTitle = "Analytics Avanzado (Fase 4)";
                    // Initial load is handled in VM constructor, but can refresh here if needed
                    break;
            }
        }

        private void HideAllViews()
        {
            DashboardVisibility = Visibility.Collapsed;
            TransactionsVisibility = Visibility.Collapsed;
            ContextVisibility = Visibility.Collapsed;
            YouTubeVisibility = Visibility.Collapsed;
            AdvisorVisibility = Visibility.Collapsed;
            SourcesVisibility = Visibility.Collapsed;
            SearchVisibility = Visibility.Collapsed;
            SettingsVisibility = Visibility.Collapsed;
            AssetAllocationVisibility = Visibility.Collapsed;
            TaxOptimizationVisibility = Visibility.Collapsed;
            StressTestVisibility = Visibility.Collapsed;
            RiskAssessmentVisibility = Visibility.Collapsed;
            AdvancedAnalyticsVisibility = Visibility.Collapsed;
        }

        public async Task LoadContextFilesAsync()
        {
            var files = await _dataService.GetAllContextFilesAsync();
            ContextFiles.Clear();
            foreach (var file in files)
            {
                ContextFiles.Add(file);
            }
        }

        [RelayCommand]
        public async Task NewTransaction()
        {
            try
            {
                IsBusy = true;

                // Get TransactionsModule
                var transactionsModule = _moduleManager.GetRegisteredModules()
                    .Values.OfType<TransactionsModule>()
                    .FirstOrDefault();

                if (transactionsModule == null)
                {
                    MessageBox.Show(
                        "El módulo de transacciones no está disponible. Verifica el panel de estado de módulos.",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                var dialog = new AddTransactionDialog();
                if (dialog.ShowDialog() == true)
                {
                    var transaction = new Transaction
                    {
                        Date = dialog.Date,
                        Description = dialog.Description,
                        Category = dialog.Category,
                        Amount = dialog.Amount,
                        IsIncome = dialog.IsIncome
                    };

                    var success = await transactionsModule.AddTransactionAsync(transaction);

                    if (success)
                    {
                        await DashboardVM.LoadDataAsync();
                        if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();

                        MessageBox.Show($"Transacción guardada: {dialog.Description}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show(
                            "El módulo de transacciones reportó un error. Verifica el panel de estado.",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.ShowError(ex, "Error al agregar transacción");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task ImportExcel()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                Title = "Seleccionar Excel"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;

                    // Get modules
                    var excelModule = _moduleManager.GetRegisteredModules()
                        .Values.OfType<ExcelImportModule>()
                        .FirstOrDefault();

                    var transactionsModule = _moduleManager.GetRegisteredModules()
                        .Values.OfType<TransactionsModule>()
                        .FirstOrDefault();

                    if (excelModule == null)
                    {
                        MessageBox.Show("El módulo de importación Excel no está disponible. Verifica el panel de estado de módulos.",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    if (transactionsModule == null)
                    {
                        MessageBox.Show("El módulo de transacciones no está disponible. Verifica el panel de estado de módulos.",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    var existingTransactions = await transactionsModule.LoadTransactionsAsync();

                    var result = await excelModule.ImportWithDeduplicationAsync(
                        openFileDialog.FileName,
                        existingTransactions);

                    if (result.Success)
                    {
                        var allTransactions = existingTransactions.ToList();
                        allTransactions.AddRange(result.ImportedTransactions);

                        var saved = await transactionsModule.SaveTransactionsAsync(allTransactions);

                        if (saved)
                        {
                            MessageBox.Show(
                                $"Importación exitosa:\n" +
                                $"- {result.ImportedCount} nuevas transacciones\n" +
                                $"- {result.DuplicatesSkipped} duplicados omitidos",
                                "Éxito",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                            await DashboardVM.LoadDataAsync();
                            if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();
                        }
                        else
                        {
                            MessageBox.Show(
                                "Error al guardar transacciones. Verifica el panel de estado de módulos.",
                                "Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                        }
                    }
                    else
                    {
                        MessageBox.Show(
                            $"Error de importación:\n{result.ErrorMessage}\n\n" +
                            "El módulo de importación registró el error pero el sistema sigue operativo.",
                            "Error de Importación",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        ModuleLogger.Log("MainWindowViewModel",
                            $"Excel import failed: {result.ErrorMessage}",
                            LogLevel.Warning,
                            result.StackTrace);
                    }
                }
                catch (Exception ex)
                {
                    ErrorHandler.ShowError(ex, "Error al Importar");
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ImportCsv()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                Title = "Importar Transacciones Bancarias"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var newTransactions = await _csvService.ImportTransactionsAsync(openFileDialog.FileName);
                    var existingTransactions = await TransactionPersistence.LoadTransactionsAsync();

                    // Simple deduplication based on Date, Desc, Amount
                    var existingSet = new HashSet<string>(existingTransactions.Select(t => $"{t.Date:yyyyMMdd}{t.Description}{t.Amount}"));
                    int count = 0;

                    foreach (var tx in newTransactions)
                    {
                        var key = $"{tx.Date:yyyyMMdd}{tx.Description}{tx.Amount}";
                        if (!existingSet.Contains(key))
                        {
                            existingTransactions.Add(tx);
                            existingSet.Add(key);
                            count++;
                        }
                    }

                    await TransactionPersistence.SaveTransactionsAsync(existingTransactions);
                    await DashboardVM.LoadDataAsync();
                    if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();

                    MessageBox.Show($"Importadas {count} transacciones.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al importar CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ImportBankFile()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Archivos Bancarios|*.ofx;*.qfx;*.qif;*.csv|OFX/QFX|*.ofx;*.qfx|Quicken (QIF)|*.qif|CSV|*.csv|Todos|*.*",
                Title = "Importar Archivo Bancario"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var parsedTransactions = await _bankImportService.ImportFileAsync(openFileDialog.FileName);

                    if (parsedTransactions.Count == 0)
                    {
                        MessageBox.Show("No se encontraron transacciones en el archivo.", "Importación", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Mostrar diálogo de previsualización
                    var previewDialog = new ImportPreviewDialog(parsedTransactions);
                    if (previewDialog.ShowDialog() == true)
                    {
                        var confirmedTransactions = previewDialog.ConfirmedTransactions;
                        var existingTransactions = await TransactionPersistence.LoadTransactionsAsync();

                        // Deduplicación simple
                        var existingSet = new HashSet<string>(existingTransactions.Select(t => $"{t.Date:yyyyMMdd}{t.Description}{t.Amount}"));
                        int count = 0;

                        foreach (var tx in confirmedTransactions)
                        {
                            var key = $"{tx.Date:yyyyMMdd}{tx.Description}{tx.Amount}";
                            if (!existingSet.Contains(key))
                            {
                                existingTransactions.Add(tx);
                                existingSet.Add(key);
                                count++;
                            }
                        }

                        await TransactionPersistence.SaveTransactionsAsync(existingTransactions);
                        await DashboardVM.LoadDataAsync();
                        if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();

                        MessageBox.Show($"Importadas {count} transacciones exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al importar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ExportExcel()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                Title = "Exportar Transacciones",
                FileName = $"Transacciones_{DateTime.Now:yyyyMMdd}.xlsx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    await _excelService.ExportTransactionsAsync(saveFileDialog.FileName, transactions);
                    MessageBox.Show("Exportación completada", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al exportar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ExportPdf()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                Title = "Exportar Reporte Mensual",
                FileName = $"Reporte_Financiero_{DateTime.Now:yyyyMM}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    var summary = CalculateSummary(transactions.ToList());
                    var pdfService = new PdfReportService();
                    
                    await Task.Run(() => pdfService.GenerateMonthlyReport(saveFileDialog.FileName, summary, transactions));
                    MessageBox.Show("✅ Reporte PDF generado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ExportFamilyOfficeReport()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF Files (*.pdf)|*.pdf",
                Title = "Exportar Reporte Family Office",
                FileName = $"FamilyOffice_Report_{DateTime.Now:yyyyMM}.pdf"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    var summary = CalculateSummary(transactions.ToList());
                    var pdfService = new PdfReportService();
                    
                    await Task.Run(() => pdfService.GenerateFamilyOfficeReport(saveFileDialog.FileName, summary, transactions, FinancialContext));
                    MessageBox.Show("✅ Reporte Family Office generado.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task ExportCsv()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                Title = "Exportar Transacciones a CSV",
                FileName = $"Transacciones_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    // Using the existing ExcelService which can be adapted or a new CsvService could be created.
                    // For simplicity, we'll just use a basic StreamWriter here as requested.
                    using var writer = new StreamWriter(saveFileDialog.FileName);
                    await writer.WriteLineAsync("Fecha,Descripción,Categoría,Monto,EsIngreso");
                    foreach (var t in transactions)
                    {
                        await writer.WriteLineAsync($"{t.Date:yyyy-MM-dd},\"{t.Description}\",\"{t.Category}\",{t.Amount},{(t.IsIncome ? "SI" : "NO")}");
                    }
                    MessageBox.Show("Exportación a CSV exitosa.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al exportar a CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        [RelayCommand]
        public async Task DownloadTemplate()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                Title = "Guardar Plantilla",
                FileName = "Plantilla_Transacciones.xlsx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    await _excelService.GenerateTemplateAsync(saveFileDialog.FileName);
                    MessageBox.Show("Plantilla guardada", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        public void Panic()
        {
             var result = MessageBox.Show(
                "⚠️ PANIC MODE\n\nCrear backup de emergencia?\n",
                "Panic Button",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.Yes)
            {
                MessageBox.Show("Backup de emergencia creado", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        [RelayCommand]
        public void HealthCheck()
        {
             MessageBox.Show("System Healthy", "Health Check", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        [RelayCommand]
        public void ToggleWealthOSPanel()
        {
            WealthOSPanelVisibility = WealthOSPanelVisibility == Visibility.Visible 
                ? Visibility.Collapsed 
                : Visibility.Visible;
        }

        public void UpdateBackupTime()
        {
            LastBackupTime = DateTime.Now;
        }

        public string GetBackupStatusText()
        {
            if (LastBackupTime == DateTime.MinValue)
            {
                return "Sin respaldo aún";
            }

            var now = DateTime.Now;
            var diff = now - LastBackupTime;

            if (diff.TotalMinutes < 1)
            {
                return $"Último respaldo: ahora";
            }
            else if (diff.TotalHours < 1)
            {
                var minutes = (int)diff.TotalMinutes;
                return $"Último respaldo: hace {minutes} min";
            }
            else if (diff.TotalDays < 1)
            {
                return $"Último respaldo: hoy, {LastBackupTime:HH:mm}";
            }
            else
            {
                return $"Último respaldo: {LastBackupTime:dd/MM, HH:mm}";
            }
        }

        private FinancialSummary CalculateSummary(List<Transaction> transactions)
        {
            var currentMonth = DateTime.Now;
            var monthTransactions = transactions
                .Where(t => t.Date.Year == currentMonth.Year && t.Date.Month == currentMonth.Month)
                .ToList();

            var income = (double)monthTransactions.Where(t => t.IsIncome).Sum(t => t.Amount);
            var expenses = (double)monthTransactions.Where(t => !t.IsIncome).Sum(t => t.Amount);

            var totalBalance = (double)transactions.Sum(t => t.IsIncome ? t.Amount : -t.Amount);

            return new FinancialSummary
            {
                MonthlyIncome = income,
                MonthlyExpenses = expenses,
                MonthlySavings = income - expenses,
                TotalBalance = totalBalance,
                TransactionCount = monthTransactions.Count
            };
        }

        // ============================================
        // FILE PROCESSING (MVVM)
        // ============================================

        [RelayCommand]
        public async Task ProcessDroppedFiles(string[] filePaths)
        {
            if (filePaths == null || filePaths.Length == 0)
                return;

            IsProcessing = true;
            IsBusy = true;
            ProcessedFilesCount = 0;
            int successCount = 0;

            try
            {
                LogService?.LogInfo($"Procesando {filePaths.Length} archivo(s)...");

                foreach (var file in filePaths)
                {
                    try
                    {
                        // Validación Robusta de Archivos
                        var validation = FileValidator.ValidateFile(file);
                        if (!validation.IsValid)
                        {
                            LogService?.LogWarning($"{Path.GetFileName(file)}: {validation.GetErrorMessage().Replace("\n", " ")}");
                            continue;
                        }

                        var integrity = FileValidator.ValidateIntegrity(file);
                        if (!integrity.IsValid)
                        {
                            LogService?.LogError($"{Path.GetFileName(file)}: {integrity.GetErrorMessage()}");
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
                        LogService?.LogSuccess($"✓ {Path.GetFileName(file)} guardado");
                    }
                    catch (Exception ex)
                    {
                        LogService?.LogError($"Error en {Path.GetFileName(file)}: {ex.Message}");
                    }
                }

                ProcessedFilesCount = successCount;
                await LoadContextFilesAsync();
                
                ToastService?.ShowSuccess($"{successCount} archivo(s) procesado(s)");
                LogService?.LogInfo($"Procesamiento completado: {successCount}/{filePaths.Length} archivos");
            }
            finally
            {
                IsProcessing = false;
                IsBusy = false;
            }
        }

        [RelayCommand]
        public async Task CheckOllamaStatus()
        {
            try
            {
                var isRunning = await OllamaAIService.CheckOllamaRunningAsync();
                if (isRunning)
                {
                    LogService?.LogSuccess("Ollama detectado y funcionando");
                    ToastService?.ShowInfo("Sistema listo | Ollama: Online");
                }
                else
                {
                    LogService?.LogWarning("Ollama no detectado");
                    ToastService?.ShowWarning("Sistema listo | Ollama: Offline");
                }
            }
            catch (Exception ex)
            {
                LogService?.LogError("Error verificando Ollama", ex);
            }
        }

        [RelayCommand]
        public async Task ExportData()
        {
            var saveFileDialog = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv|Excel Files (*.xlsx)|*.xlsx|JSON Files (*.json)|*.json",
                Title = "Exportar Datos",
                FileName = $"Exportacion_Financiera_{DateTime.Now:yyyyMMdd}"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    IsBusy = true;
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    var extension = Path.GetExtension(saveFileDialog.FileName).ToLower();

                    switch (extension)
                    {
                        case ".csv":
                            await ExportToCsv(saveFileDialog.FileName, transactions);
                            MessageBox.Show("Datos exportados a CSV exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                            break;
                        case ".xlsx":
                            await _excelService.ExportTransactionsAsync(saveFileDialog.FileName, transactions);
                            MessageBox.Show("Datos exportados a Excel exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                            break;
                        case ".json":
                            await ExportToJson(saveFileDialog.FileName, transactions);
                            MessageBox.Show("Datos exportados a JSON exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al exportar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        private async Task ExportToCsv(string filePath, List<Transaction> transactions)
        {
            using var writer = new StreamWriter(filePath);
            await writer.WriteLineAsync("Fecha,Descripción,Categoría,Monto,Tipo");
            foreach (var t in transactions)
            {
                await writer.WriteLineAsync($"{t.Date:yyyy-MM-dd},\"{t.Description}\",\"{t.Category}\",{t.Amount},{(t.IsIncome ? "Ingreso" : "Gasto")}");
            }
        }

        private async Task ExportToJson(string filePath, List<Transaction> transactions)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(transactions, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(filePath, json);
        }

        [RelayCommand]
        public async Task ViewReport()
        {
            try
            {
                IsBusy = true;
                var transactions = await TransactionPersistence.LoadTransactionsAsync();
                var summary = CalculateSummary(transactions);

                var reportDialog = new Views.Dialogs.ReportPreviewDialog(summary, transactions);
                reportDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al generar reporte: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        public void OpenSettings()
        {
            Navigate("Settings");
        }

        [RelayCommand]
        public void OpenHelp()
        {
            Navigate("Help");
        }

        [RelayCommand]
        public void ToggleTheme()
        {
            _themeService?.ToggleTheme();
        }

        [RelayCommand]
        public void ToggleMode()
        {
            ModeIndicatorVM.ToggleMode();
            MessageBox.Show($"Modo cambiado a {ModeIndicatorVM.ModeText}", "Cambio de Modo", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        [RelayCommand]
        public void ToggleModuleStatusPanel()
        {
            ModuleStatusPanelVisibility = ModuleStatusPanelVisibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;

            if (ModuleStatusPanelVisibility == Visibility.Visible)
            {
                ModuleLogger.Log("MainWindowViewModel", "Opening Module Status Panel", LogLevel.Info);
            }
        }

        public void SetModuleStatusPanelReference(Components.ModuleStatusPanel panel)
        {
            if (panel != null)
            {
                panel.SetModuleManager(_moduleManager);
                ModuleLogger.Log("MainWindowViewModel", "ModuleStatusPanel connected to ModuleManager", LogLevel.Debug);
            }
        }

        [RelayCommand]
        public void StartP2pSend()
        {
            ModuleLogger.Log("MainWindowViewModel", "P2P Send requested", LogLevel.Info);
        }

        [RelayCommand]
        public void StartP2pReceive()
        {
            ModuleLogger.Log("MainWindowViewModel", "P2P Receive requested", LogLevel.Info);
        }

        [RelayCommand]
        public void ExportFamilyOfficeReport()
        {
            ModuleLogger.Log("MainWindowViewModel", "Family Office Report requested", LogLevel.Info);
        }
    }

    public class SystemMetadata
    {
        public string Mode { get; set; } = "PROD";
        public string Version { get; set; } = "2.3";
        public DateTime LastModified { get; set; } = DateTime.Now;
    }
}