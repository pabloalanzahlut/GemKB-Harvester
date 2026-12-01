using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public partial class DashboardSummaryPanelViewModel : BaseViewModel
    {
        private readonly IFinancialEngine _financialEngine;
        private readonly ITransactionService _transactionService;

        [ObservableProperty]
        private decimal _totalIncome;

        [ObservableProperty]
        private decimal _totalExpenses;

        [ObservableProperty]
        private decimal _netCashFlow;

        [ObservableProperty]
        private decimal _savingsRate;

        [ObservableProperty]
        private string _formattedIncome = "€0";

        [ObservableProperty]
        private string _formattedExpenses = "€0";

        [ObservableProperty]
        private string _formattedNetCashFlow = "€0";

        [ObservableProperty]
        private string _formattedSavingsRate = "0%";

        [ObservableProperty]
        private string _contextualMessage = string.Empty;

        [ObservableProperty]
        private SolidColorBrush _netCashFlowColor = Brushes.Gray;

        [ObservableProperty]
        private SolidColorBrush _savingsRateColor = Brushes.Gray;

        [ObservableProperty]
        private bool _hasData;

        [ObservableProperty]
        private decimal _monthlySavings;

        [ObservableProperty]
        private string _savingsStatusMessage = string.Empty;

        [ObservableProperty]
        private decimal _debtToAssetRatio;

        [ObservableProperty]
        private double _healthScore;

        [ObservableProperty]
        private SolidColorBrush _healthScoreColor = Brushes.Gray;

        [ObservableProperty]
        private string _healthScoreStatus = string.Empty;

        // Constructor para Dependency Injection
        public DashboardSummaryPanelViewModel(IFinancialEngine financialEngine, ITransactionService transactionService)
        {
            _financialEngine = financialEngine ?? throw new ArgumentNullException(nameof(financialEngine));
            _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
        }

        // Constructor por defecto para compatibilidad con XAML
        public DashboardSummaryPanelViewModel()
        {
            _financialEngine = new FinancialEngine();
            // Crear servicios necesarios para TransactionService
            var excelImporter = new ExcelImporter();
            var duplicateDetectionService = new DuplicateDetectionService();
            _transactionService = new TransactionService(excelImporter, duplicateDetectionService, _financialEngine);
        }

        public async Task LoadMetricsAsync()
        {
            try
            {
                var transactions = await _transactionService.LoadTransactionsAsync();
                var summary = _financialEngine.GenerateFinancialSummary(transactions);

                TotalIncome = summary.TotalIncome;
                TotalExpenses = summary.TotalExpenses;
                NetCashFlow = summary.NetSavings;
                SavingsRate = summary.SavingsRate;
                MonthlySavings = summary.NetSavings;
                DebtToAssetRatio = summary.DebtToEquityRatio;
                HealthScore = summary.HealthScore;

                UpdateFormattedValues();
                UpdateColors();
                UpdateHealthScoreStatus();
                ContextualMessage = GenerateContextualMessage();
                SavingsStatusMessage = GenerateSavingsStatusMessage();
                HasData = transactions.Any();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando métricas: {ex.Message}");
            }
        }

        private void UpdateFormattedValues()
        {
            FormattedIncome = $"{TotalIncome:C}";
            FormattedExpenses = $"{TotalExpenses:C}";
            FormattedNetCashFlow = $"{NetCashFlow:C}";
            FormattedSavingsRate = $"{SavingsRate:F1}%";
        }

        private void UpdateColors()
        {
            NetCashFlowColor = NetCashFlow >= 0
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981"))
                : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"));

            SavingsRateColor = SavingsRate switch
            {
                >= 50 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                >= 20 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")),
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"))
            };

            HealthScoreColor = HealthScore switch
            {
                >= 80 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                >= 60 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
                >= 40 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")),
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"))
            };
        }

        private void UpdateHealthScoreStatus()
        {
            HealthScoreStatus = HealthScore switch
            {
                >= 80 => "Excelente",
                >= 60 => "Bueno",
                >= 40 => "Regular",
                _ => "Necesita atención"
            };
        }

        private string GenerateSavingsStatusMessage()
        {
            if (!HasData)
            {
                return "Sin datos suficientes";
            }

            if (MonthlySavings < 0)
            {
                return "Gastando más de lo que ganas";
            }

            if (SavingsRate >= 50)
            {
                return "¡Ahorrando agresivamente!";
            }

            if (SavingsRate >= 20)
            {
                return "Ahorro saludable";
            }

            return "Considera aumentar ahorros";
        }

        private string GenerateContextualMessage()
        {
            if (!HasData)
            {
                return "Agrega transacciones para ver tu resumen financiero.";
            }

            if (NetCashFlow < 0)
            {
                return "Tu flujo de caja está en negativo. Revisa tus gastos.";
            }

            if (SavingsRate < 20)
            {
                return $"Tu tasa de ahorro ({SavingsRate:F1}%) está por debajo del mínimo recomendado (20%).";
            }

            if (SavingsRate >= 50)
            {
                return "¡Excelente! Tu tasa de ahorro te acerca a la independencia financiera.";
            }

            return $"Tu situación financiera está saludable con un ahorro del {SavingsRate:F1}%.";
        }

        public async Task<Dictionary<string, decimal>> GetExpensesByCategoryAsync()
        {
            var transactions = await _transactionService.LoadTransactionsAsync();
            return _financialEngine.CalculateExpensesByCategory(transactions);
        }

        public async Task<Dictionary<string, decimal>> GetIncomeByCategoryAsync()
        {
            var transactions = await _transactionService.LoadTransactionsAsync();
            return _financialEngine.CalculateIncomeByCategory(transactions);
        }
    }
}
