using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Diagnostics;

namespace FinanzasPersonal.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        private readonly ChartService _chartService;

        [ObservableProperty]
        private FinancialSummary _summary = new();

        [ObservableProperty]
        private List<Transaction> _recentTransactions = new();

        [ObservableProperty]
        private ISeries[] _incomeExpenseSeries = Array.Empty<ISeries>();

        [ObservableProperty]
        private Axis[] _xAxes = Array.Empty<Axis>();

        [ObservableProperty]
        private Axis[] _yAxes = Array.Empty<Axis>();

        [ObservableProperty]
        private ISeries[] _categoryPieSeries = Array.Empty<ISeries>();

        [ObservableProperty]
        private string _quickStatsText = "Cargando...";

        public DashboardViewModel()
        {
            _chartService = new ChartService();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                var all = await TransactionPersistence.LoadTransactionsAsync();
                var summary = CalculateSummary(all);
                var recent = all.OrderByDescending(t => t.Date).Take(10).ToList();

                Summary = summary;
                RecentTransactions = recent;
                
                if (Summary.TransactionCount == 0)
                {
                    QuickStatsText = "No hay datos para mostrar.";
                }
                else
                {
                    QuickStatsText = $@"📊 Resumen Rápido
- Transacciones: {all.Count}
- Ingresos Mes: €{Summary.MonthlyIncome:N2}
- Gastos Mes: €{Summary.MonthlyExpenses:N2}
- Ahorro Neto: €{Summary.MonthlySavings:N2}";
                }

                await Task.Run(() =>
                {
                    var incomeSeries = _chartService.GetIncomeExpenseSeries(all);
                    var xAxes = _chartService.GetXAxes();
                    var yAxes = _chartService.GetYAxes();
                    var pieSeries = _chartService.GetCategoryDistributionSeries(all);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        IncomeExpenseSeries = incomeSeries;
                        XAxes = xAxes;
                        YAxes = yAxes;
                        CategoryPieSeries = pieSeries;
                    });
                });
            }
            catch (Exception ex)
            {
                QuickStatsText = "No se pudieron cargar las estadísticas.";
                Debug.WriteLine($"Error al cargar estadísticas: {ex.Message}");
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
    }
}