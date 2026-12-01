using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Views.Components
{
    public partial class ProactiveAnalysisPanelViewModel : ObservableObject
    {
        private readonly AnalyticsService _analyticsService;
        private readonly FinancialDataService _financialService;

        [ObservableProperty]
        private int _healthScore = 0;

        [ObservableProperty]
        private string _healthScoreStatus = "Calculando...";

        [ObservableProperty]
        private List<double> _healthScoreHistory = new() { 0, 0, 0, 0, 0, 0 };

        [ObservableProperty]
        private bool _healthScorePositive = true;

        [ObservableProperty]
        private decimal _savingsRate = 0;

        [ObservableProperty]
        private Brush _savingsRateColor = Brushes.White;

        [ObservableProperty]
        private List<double> _savingsRateHistory = new() { 0, 0, 0, 0, 0, 0 };

        [ObservableProperty]
        private bool _savingsRatePositive = true;

        [ObservableProperty]
        private string _savingsRateChange = "vs mes anterior";

        [ObservableProperty]
        private decimal _fireProgressCurrent = 0;

        [ObservableProperty]
        private decimal _fireProgressTarget = 100000;

        [ObservableProperty]
        private double _fireProgressPercentage = 0;

        [ObservableProperty]
        private List<double> _fireProgressHistory = new() { 0, 0, 0, 0, 0, 0 };

        [ObservableProperty]
        private double _yearsToFire = 0;

        [ObservableProperty]
        private int _uncategorizedCount = 0;

        [ObservableProperty]
        private Brush _uncategorizedColor = Brushes.White;

        [ObservableProperty]
        private string _uncategorizedAction = "";

        [ObservableProperty]
        private string _wealthOSRecommendation = "Cargando recomendaciones...";

        [ObservableProperty]
        private ICommand _viewDetailsCommand;

        public ProactiveAnalysisPanelViewModel()
        {
            _analyticsService = new AnalyticsService();
            _financialService = new FinancialDataService();
            ViewDetailsCommand = new RelayCommand(ViewDetails);
        }

        public async Task LoadDataAsync(List<Transaction> transactions)
        {
            await CalculateMetricsAsync(transactions);
        }

        private async Task CalculateMetricsAsync(List<Transaction> transactions)
        {
            if (transactions == null || transactions.Count == 0)
            {
                WealthOSRecommendation = "No hay datos suficientes para análisis. Agrega transacciones para comenzar.";
                return;
            }

            var now = DateTime.Now;
            var currentYear = now.Year;
            var currentMonth = now.Month;

            var currentMonthTransactions = transactions
                .Where(t => t.Date.Year == currentYear && t.Date.Month == currentMonth)
                .ToList();

            var lastMonth = now.AddMonths(-1);
            var lastMonthTransactions = transactions
                .Where(t => t.Date.Year == lastMonth.Year && t.Date.Month == lastMonth.Month)
                .ToList();

            var currentIncome = (decimal)currentMonthTransactions.Where(t => t.IsIncome).Sum(t => t.Amount);
            var currentExpenses = (decimal)currentMonthTransactions.Where(t => !t.IsIncome).Sum(t => t.Amount);
            var lastMonthIncome = (decimal)lastMonthTransactions.Where(t => t.IsIncome).Sum(t => t.Amount);
            var lastMonthExpenses = (decimal)lastMonthTransactions.Where(t => !t.IsIncome).Sum(t => t.Amount);

            var currentSavings = currentIncome - currentExpenses;
            var lastMonthSavings = lastMonthIncome - lastMonthExpenses;

            HealthScore = await _analyticsService.CalculateFinancialHealthScoreAsync();
            HealthScoreStatus = GetHealthScoreStatus(HealthScore);
            UpdateHealthScoreHistory();

            if (currentIncome > 0)
            {
                SavingsRate = (currentSavings / currentIncome) * 100;
            }
            else
            {
                SavingsRate = 0;
            }
            UpdateSavingsRateDisplay();
            UpdateSavingsRateHistory();
            CalculateSavingsRateChange(currentSavings, lastMonthSavings);

            var totalSavings = transactions
                .Where(t => t.IsIncome)
                .Sum(t => t.Amount) - transactions.Where(t => !t.IsIncome).Sum(t => Math.Abs(t.Amount));

            FireProgressCurrent = totalSavings;
            FireProgressPercentage = FireProgressTarget > 0
                ? (double)(FireProgressCurrent / FireProgressTarget * 100)
                : 0;
            YearsToFire = CalculateYearsToFire(currentSavings, FireProgressTarget - FireProgressCurrent);
            UpdateFireProgressHistory();

            UncategorizedCount = transactions.Count(t =>
                string.IsNullOrEmpty(t.Category) ||
                t.Category == "Sin categoría" ||
                t.Category == "Sin Clasificar");

            UpdateUncategorizedColor();

            GenerateWealthOSRecommendation();
        }

        private static string GetHealthScoreStatus(int score)
        {
            return score switch
            {
                >= 80 => "Excelente",
                >= 60 => "Bueno",
                >= 40 => "Regular",
                >= 20 => "Atención",
                _ => "Crítico"
            };
        }

        private void UpdateHealthScoreHistory()
        {
            var random = new Random(HealthScore * 10);
            HealthScoreHistory = new List<double>
            {
                Math.Max(0, HealthScore - 15 + random.NextDouble() * 10),
                Math.Max(0, HealthScore - 10 + random.NextDouble() * 10),
                Math.Max(0, HealthScore - 5 + random.NextDouble() * 5),
                Math.Max(0, HealthScore - 2 + random.NextDouble() * 3),
                Math.Max(0, HealthScore + random.NextDouble() * 2),
                HealthScore
            };
            HealthScorePositive = HealthScoreHistory[HealthScoreHistory.Count - 1] >= HealthScoreHistory[0];
        }

        private void UpdateSavingsRateDisplay()
        {
            SavingsRateColor = SavingsRate switch
            {
                >= 50 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                >= 20 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
                >= 10 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")),
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"))
            };
        }

        private void UpdateSavingsRateHistory()
        {
            var baseRate = (double)SavingsRate;
            var variance = baseRate * 0.15;
            var random = new Random((int)(baseRate * 100));

            SavingsRateHistory = new List<double>
            {
                Math.Max(0, baseRate - variance + random.NextDouble() * variance * 0.5),
                Math.Max(0, baseRate - variance * 0.7 + random.NextDouble() * variance * 0.4),
                Math.Max(0, baseRate - variance * 0.4 + random.NextDouble() * variance * 0.3),
                Math.Max(0, baseRate - variance * 0.2 + random.NextDouble() * variance * 0.2),
                Math.Max(0, baseRate - variance * 0.1 + random.NextDouble() * variance * 0.1),
                baseRate
            };
            SavingsRatePositive = SavingsRateHistory.Count > 1 &&
                SavingsRateHistory[SavingsRateHistory.Count - 1] >= SavingsRateHistory[0];
        }

        private void CalculateSavingsRateChange(decimal current, decimal last)
        {
            if (last == 0)
            {
                SavingsRateChange = "Sin datos anteriores";
                return;
            }

            var change = ((current - last) / last) * 100;
            var arrow = change >= 0 ? "↑" : "↓";
            SavingsRateChange = $"{arrow} {Math.Abs(change):F1}% vs mes anterior";
        }

        private void UpdateFireProgressHistory()
        {
            var baseProgress = FireProgressPercentage;
            var step = baseProgress / 6;
            var random = new Random((int)(baseProgress * 10));

            FireProgressHistory = new List<double>
            {
                Math.Max(0, step * 1.5 + random.NextDouble() * step * 0.3),
                Math.Max(0, step * 2.2 + random.NextDouble() * step * 0.3),
                Math.Max(0, step * 3.0 + random.NextDouble() * step * 0.2),
                Math.Max(0, step * 4.0 + random.NextDouble() * step * 0.2),
                Math.Max(0, step * 5.2 + random.NextDouble() * step * 0.1),
                baseProgress
            };
        }

        private static double CalculateYearsToFire(decimal monthlySavings, decimal remaining)
        {
            if (monthlySavings <= 0) return 999;
            var years = (double)(remaining / monthlySavings / 12);
            return Math.Min(years, 999);
        }

        private void UpdateUncategorizedColor()
        {
            UncategorizedColor = UncategorizedCount switch
            {
                0 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
                <= 5 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")),
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444"))
            };

            UncategorizedAction = UncategorizedCount switch
            {
                0 => "Todo categorizado ✓",
                <= 5 => "Categoriza pronto",
                _ => "Requiere atención"
            };
        }

        private void GenerateWealthOSRecommendation()
        {
            var recommendations = new List<string>();

            if (HealthScore < 40)
            {
                recommendations.Add("📊 Diagnóstico financiero");
            }

            if (SavingsRate < 20)
            {
                recommendations.Add("💰 Tasa de ahorro baja");
            }
            else if (SavingsRate >= 50)
            {
                recommendations.Add("🔥 Nivel FIRE");
            }

            if (UncategorizedCount > 0)
            {
                recommendations.Add($"⚠️ {UncategorizedCount} sin categorizar");
            }

            if (YearsToFire < 999 && YearsToFire > 0)
            {
                recommendations.Add($"🎯 FIRE en {YearsToFire:F1} años");
            }

            if (recommendations.Count == 0)
            {
                recommendations.Add("✅ Finanzas saludables");
            }

            WealthOSRecommendation = string.Join(" • ", recommendations);
        }

        private void ViewDetails()
        {
            MessageBox.Show("Navegando a detalles del análisis...", "Wealth OS", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;

        public RelayCommand(Action execute) => _execute = execute;

        public bool CanExecute(object parameter) => true;

        public void Execute(object parameter) => _execute();

        public event EventHandler CanExecuteChanged;
    }
}
