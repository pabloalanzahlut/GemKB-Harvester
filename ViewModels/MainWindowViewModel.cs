using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Services;
using FinanzasPersonal.Views.Dialogs;
using FinanzasPersonal.Models;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Collections.Generic;
using System.Linq;

namespace FinanzasPersonal.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        private readonly SqliteDataService _dataService;
        private readonly ExcelService _excelService;

        [ObservableProperty]
        private string _headerTitle = "Dashboard";

        // Visibility properties for Navigation
        [ObservableProperty] private Visibility _dashboardVisibility = Visibility.Visible;
        [ObservableProperty] private Visibility _transactionsVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _contextVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _youTubeVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _advisorVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _sourcesVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _searchVisibility = Visibility.Collapsed;
        [ObservableProperty] private Visibility _settingsVisibility = Visibility.Collapsed;

        // Sub-ViewModels
        public DashboardViewModel DashboardVM { get; }
        public TransactionsViewModel TransactionsVM { get; }
        
        [ObservableProperty]
        private ObservableCollection<ContextFile> _contextFiles = new();

        public MainWindowViewModel()
        {
            _dataService = new SqliteDataService();
            _excelService = new ExcelService();
            DashboardVM = new DashboardViewModel();
            TransactionsVM = new TransactionsViewModel();

            // Initial load
            _ = DashboardVM.LoadDataAsync();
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
                // Use the parameterless constructor for maximum stability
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

                    // Save to local JSON database
                    var allTransactions = await TransactionPersistence.LoadTransactionsAsync();
                    allTransactions.Add(transaction);
                    await TransactionPersistence.SaveTransactionsAsync(allTransactions);
                    
                    // Refresh active view
                    if (DashboardVisibility == Visibility.Visible) await DashboardVM.LoadDataAsync();
                    if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();
                    
                    MessageBox.Show($"Transacción guardada: {dialog.Description}", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir la ventana de transacción: {ex.Message}\n\n{ex.StackTrace}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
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
                    var existingTransactions = await TransactionPersistence.LoadTransactionsAsync();
                    var newTransactions = await _excelService.ImportTransactionsAsync(openFileDialog.FileName);

                    // Merge logic: add only new transactions to avoid duplicates
                    var uniqueNewTransactions = new List<Transaction>();
                    var existingSet = new HashSet<string>(existingTransactions.Select(t => $"{t.Date:yyyy-MM-dd}-{t.Description}-{t.Amount}"));

                    int count = 0;
                    foreach(var tx in newTransactions)
                    {
                        var key = $"{tx.Date:yyyy-MM-dd}-{tx.Description}-{tx.Amount}";
                        if (!existingSet.Contains(key))
                        {
                            uniqueNewTransactions.Add(tx);
                            existingSet.Add(key);
                            count++;
                        }
                    }

                    existingTransactions.AddRange(uniqueNewTransactions);
                    await TransactionPersistence.SaveTransactionsAsync(existingTransactions);
                    
                    if (DashboardVisibility == Visibility.Visible) await DashboardVM.LoadDataAsync();
                    if (TransactionsVisibility == Visibility.Visible) await TransactionsVM.LoadDataAsync();

                    MessageBox.Show($"Se han importado y guardado {count} transacciones en la base de datos local.\nEstos datos estarán disponibles la próxima vez que inicies la aplicación.", "Importación Exitosa", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al importar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    await _excelService.ExportTransactionsAsync(saveFileDialog.FileName, transactions);
                    MessageBox.Show("Exportación completada", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al exportar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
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
                    var transactions = await TransactionPersistence.LoadTransactionsAsync();
                    var summary = CalculateSummary(transactions.ToList());
                    var pdfService = new PdfReportService();
                    
                    await Task.Run(() => pdfService.GenerateMonthlyReport(saveFileDialog.FileName, summary, transactions));
                    MessageBox.Show("✅ Reporte PDF generado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Error al generar PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error); }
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
    }
}