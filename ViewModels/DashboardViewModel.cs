using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.Services;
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
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Concurrent;
using System.ComponentModel;

namespace FinanzasPersonal.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        private readonly IChartService _chartService;
        private readonly IFinancialDataService _financialService;
        private readonly IAnalyticsService _analyticsService;
        private readonly IFinancialContextService _financialContextService;
        private readonly IDashboardCache _cache;
        private static readonly ConcurrentDictionary<string, bool> _loadingFlags = new();

        // Contexto Financiero Completo (NUEVO - Wealth OS Integration)
        [ObservableProperty]
        private FinancialContext _financialContext = new();

        // Basic Stats
        [ObservableProperty]
        private FinancialSummary _summary = new();

        [ObservableProperty]
        private List<Transaction> _recentTransactions = new();

        [ObservableProperty]
        private List<Transaction> _allTransactions = new();

        // Filtered Transactions
        [ObservableProperty]
        private List<Transaction> _filteredTransactions = new();

        // Filter State
        [ObservableProperty]
        private string _currentFilter = "All";

        [ObservableProperty]
        private string _selectedCategoryFilter = null;

        // Sorting
        [ObservableProperty]
        private string _sortColumn = "Date";

        [ObservableProperty]
        private ListSortDirection _sortDirection = ListSortDirection.Descending;

        // Filter Commands
        [ObservableProperty]
        private ICommand _filterAllCommand;

        [ObservableProperty]
        private ICommand _filterIncomeCommand;

        [ObservableProperty]
        private ICommand _filterExpenseCommand;

        [ObservableProperty]
        private ICommand _filterByCategoryCommand;

        [ObservableProperty]
        private ICommand _sortCommand;

        // Monthly History for Display (NUEVO)
        [ObservableProperty]
        private List<MonthlyRecord> _monthlyHistory = new();

        [ObservableProperty]
        private string _monthlyTrendIndicator = "→";

        [ObservableProperty]
        private Brush _monthlyTrendColor = Brushes.White;

        // Charts
        [ObservableProperty]
        private ISeries[] _incomeExpenseSeries = Array.Empty<ISeries>();

        [ObservableProperty]
        private Axis[] _xAxes = Array.Empty<Axis>();

        [ObservableProperty]
        private Axis[] _yAxes = Array.Empty<Axis>();

        [ObservableProperty]
        private ISeries[] _categoryPieSeries = Array.Empty<ISeries>();

        // Chart Legend Styling - White text for dark background
        public SolidColorPaint LegendTextPaint { get; } = new SolidColorPaint(SKColors.White);
        public SolidColorPaint PieLegendTextPaint { get; } = new SolidColorPaint(SKColors.White);

        [ObservableProperty]
        private string _quickStatsText = "Cargando...";

        // Wealth OS Metrics - Proactive Analysis
        [ObservableProperty]
        private int _healthScore = 0;

        [ObservableProperty]
        private string _healthScoreStatus = "Calculando...";

        [ObservableProperty]
        private decimal _savingsRate = 0;

        [ObservableProperty]
        private Brush _savingsRateColor = Brushes.White;

        [ObservableProperty]
        private string _savingsRateRecommendation = "";

        // FIRE Progress
        [ObservableProperty]
        private decimal _fireProgressCurrent = 0;

        [ObservableProperty]
        private decimal _fireProgressTarget = 100000; // Default target: €100,000

        [ObservableProperty]
        private double _fireProgressPercentage = 0;

        // Uncategorized Transactions Alert
        [ObservableProperty]
        private int _uncategorizedCount = 0;

        [ObservableProperty]
        private Brush _uncategorizedColor = Brushes.White;

        // Wealth OS Recommendation
        [ObservableProperty]
        private string _wealthOSRecommendation = "Cargando recomendaciones...";

        // Financial Context Summary (NUEVO)
        [ObservableProperty]
        private string _financialContextSummary = "";

        [ObservableProperty]
        private bool _hasBusinessIdeas = false;

        [ObservableProperty]
        private int _moduleResultsCount = 0;

        [ObservableProperty]
        private List<string> _activeAlerts = new();

        // Visual Counters
        [ObservableProperty]
        private int _totalTransactions = 0;

        [ObservableProperty]
        private int _transactionsThisMonth = 0;

        [ObservableProperty]
        private string _goalProgressText = "Meta: €0 / €0";

        [ObservableProperty]
        private double _goalProgressPercentage = 0;

        // YTD Metrics (NUEVO)
        [ObservableProperty]
        private decimal _totalIncomeYTD = 0;

        [ObservableProperty]
        private decimal _totalExpensesYTD = 0;

        [ObservableProperty]
        private decimal _totalSavingsYTD = 0;

        [ObservableProperty]
        private string _bestMonth = "N/A";

        [ObservableProperty]
        private string _worstMonth = "N/A";

        [ObservableProperty]
        private decimal _consistencyScore = 0;

        // ============================================
        // PROYECCIONES (NUEVO - 100%)
        // ============================================
        
        [ObservableProperty]
        private double _projectedBalance6M = 0;

        [ObservableProperty]
        private double _projectedBalance12M = 0;

        [ObservableProperty]
        private double _projectedIncome6M = 0;

        [ObservableProperty]
        private double _projectedIncome12M = 0;

        [ObservableProperty]
        private double _projectedExpenses6M = 0;

        [ObservableProperty]
        private double _projectedExpenses12M = 0;

        [ObservableProperty]
        private double _projectedSavings6M = 0;

        [ObservableProperty]
        private double _projectedSavings12M = 0;

        [ObservableProperty]
        private string _projectionText6M = "";

        [ObservableProperty]
        private string _projectionText12M = "";

        [ObservableProperty]
        private List<MonthlyProjection> _monthlyProjections = new();

        // ============================================
        // TENDENCIAS (NUEVO - 100%)
        // ============================================
        
        [ObservableProperty]
        private double _incomeTrend3M = 0;

        [ObservableProperty]
        private double _incomeTrend6M = 0;

        [ObservableProperty]
        private double _incomeTrend12M = 0;

        [ObservableProperty]
        private string _incomeTrendDirection = "Estable";

        [ObservableProperty]
        private double _expenseTrend3M = 0;

        [ObservableProperty]
        private double _expenseTrend6M = 0;

        [ObservableProperty]
        private double _expenseTrend12M = 0;

        [ObservableProperty]
        private string _expenseTrendDirection = "Estable";

        [ObservableProperty]
        private double _savingsTrend3M = 0;

        [ObservableProperty]
        private double _savingsTrend6M = 0;

        [ObservableProperty]
        private double _savingsTrend12M = 0;

        [ObservableProperty]
        private string _savingsTrendDirection = "Estable";

        [ObservableProperty]
        private double _incomeVolatility = 0;

        [ObservableProperty]
        private double _expenseVolatility = 0;

        [ObservableProperty]
        private double _savingsConsistency = 0;

        [ObservableProperty]
        private Brush _trendIndicatorColor = Brushes.Gray;

        // ============================================
        // ANÁLISIS COMPARATIVO (NUEVO - 100%)
        // ============================================
        
        [ObservableProperty]
        private double _incomeChangeMoM = 0;

        [ObservableProperty]
        private double _expenseChangeMoM = 0;

        [ObservableProperty]
        private double _savingsChangeMoM = 0;

        [ObservableProperty]
        private double _incomeChangeYoY = 0;

        [ObservableProperty]
        private double _expenseChangeYoY = 0;

        [ObservableProperty]
        private double _savingsChangeYoY = 0;

        [ObservableProperty]
        private double _incomeVsAvg3M = 0;

        [ObservableProperty]
        private double _incomeVsAvg6M = 0;

        [ObservableProperty]
        private double _expenseVsAvg3M = 0;

        [ObservableProperty]
        private double _expenseVsAvg6M = 0;

        [ObservableProperty]
        private int _incomeRankThisMonth = 0;

        [ObservableProperty]
        private int _expenseRankThisMonth = 0;

        [ObservableProperty]
        private int _savingsRankThisMonth = 0;

        [ObservableProperty]
        private int _totalMonthsWithData = 0;

        [ObservableProperty]
        private string _rankingText = "";

        // ============================================
        // MÉTRICAS AVANZADAS WEALTH OS (NUEVO - 100%)
        // ============================================
        
        [ObservableProperty]
        private double _netWorth = 0;

        [ObservableProperty]
        private double _debtToIncomeRatio = 0;

        [ObservableProperty]
        private double _financialIndependenceRatio = 0;

        [ObservableProperty]
        private double _savingsRateTarget = 50.0;

        [ObservableProperty]
        private double _savingsRateGapToTarget = 0;

        [ObservableProperty]
        private int _dataQualityScore = 0;

        [ObservableProperty]
        private string _dataQualityText = "";

        [ObservableProperty]
        private double _yearsToFire = 0;

        [ObservableProperty]
        private DateTime? _fireDate = null;

        // Constructor para Dependency Injection
        public DashboardViewModel(
            IChartService chartService,
            IFinancialDataService financialService,
            IAnalyticsService analyticsService,
            IFinancialContextService financialContextService,
            IDashboardCache cache)
        {
            _chartService = chartService;
            _financialService = financialService;
            _analyticsService = analyticsService;
            _financialContextService = financialContextService;
            _cache = cache;

            TransactionPersistence.Cache = _cache;

            InitializeCommands();
        }

        // Constructor por defecto para compatibilidad
        public DashboardViewModel()
        {
            _chartService = new ChartService();
            var dataService = new SqliteDataService();
            _financialService = new FinancialDataService(dataService);
            _analyticsService = new AnalyticsService(_financialService);
            _financialContextService = new FinancialContextService(_financialService, dataService);
            _cache = new DashboardCache();

            TransactionPersistence.Cache = _cache;

            InitializeCommands();
        }

        private void InitializeCommands()
        {
            FilterAllCommand = new RelayCommand(ExecuteFilterAll);
            FilterIncomeCommand = new RelayCommand(ExecuteFilterIncome);
            FilterExpenseCommand = new RelayCommand(ExecuteFilterExpense);
            FilterByCategoryCommand = new RelayCommand<string>(ExecuteFilterByCategory);
            SortCommand = new RelayCommand<string>(ExecuteSort);
        }

        private void ExecuteFilterAll()
        {
            CurrentFilter = "All";
            SelectedCategoryFilter = null;
            ApplyFilters();
        }

        private void ExecuteFilterIncome()
        {
            CurrentFilter = "Income";
            SelectedCategoryFilter = null;
            ApplyFilters();
        }

        private void ExecuteFilterExpense()
        {
            CurrentFilter = "Expense";
            SelectedCategoryFilter = null;
            ApplyFilters();
        }

        private void ExecuteFilterByCategory(string category)
        {
            SelectedCategoryFilter = category;
            CurrentFilter = "Category";
            ApplyFilters();
        }

        private void ExecuteSort(string column)
        {
            if (SortColumn == column)
            {
                SortDirection = SortDirection == ListSortDirection.Ascending 
                    ? ListSortDirection.Descending 
                    : ListSortDirection.Ascending;
            }
            else
            {
                SortColumn = column;
                SortDirection = ListSortDirection.Descending;
            }
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            var query = AllTransactions.AsEnumerable();

            switch (CurrentFilter)
            {
                case "Income":
                    query = query.Where(t => t.IsIncome);
                    break;
                case "Expense":
                    query = query.Where(t => !t.IsIncome);
                    break;
                case "Category":
                    if (!string.IsNullOrEmpty(SelectedCategoryFilter))
                    {
                        query = query.Where(t => t.Category == SelectedCategoryFilter);
                    }
                    break;
            }

            var sorted = SortColumn switch
            {
                "Date" => SortDirection == ListSortDirection.Ascending 
                    ? query.OrderBy(t => t.Date) 
                    : query.OrderByDescending(t => t.Date),
                "Amount" => SortDirection == ListSortDirection.Ascending 
                    ? query.OrderBy(t => t.Amount) 
                    : query.OrderByDescending(t => t.Amount),
                "Description" => SortDirection == ListSortDirection.Ascending 
                    ? query.OrderBy(t => t.Description) 
                    : query.OrderByDescending(t => t.Description),
                "Category" => SortDirection == ListSortDirection.Ascending 
                    ? query.OrderBy(t => t.Category) 
                    : query.OrderByDescending(t => t.Category),
                "IsIncome" => SortDirection == ListSortDirection.Ascending 
                    ? query.OrderBy(t => t.IsIncome) 
                    : query.OrderByDescending(t => t.IsIncome),
                _ => query.OrderByDescending(t => t.Date)
            };

            FilteredTransactions = sorted.Take(20).ToList();
            RecentTransactions = AllTransactions.OrderByDescending(t => t.Date).Take(10).ToList();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                var loadFlags = new Dictionary<string, bool>
                {
                    ["metrics"] = false,
                    ["projections"] = false,
                    ["trends"] = false,
                    ["comparative"] = false,
                    ["advanced"] = false,
                    ["charts"] = false
                };

                var cacheKey = $"dashboard_data_{DateTime.Now:yyyyMMdd_HH}";

                var cachedData = _cache.Get<DashboardCachedData>(cacheKey);
                if (cachedData != null && !_loadingFlags.GetOrAdd("refresh", false))
                {
                    ApplyCachedData(cachedData);
                    return;
                }

                var allTask = TransactionPersistence.LoadTransactionsAsync();
                var metricsTask = LoadWealthOSMetricsCachedAsync();
                var projectionsTask = LoadProjectionsCachedAsync();
                var trendsTask = LoadTrendsCachedAsync();
                var comparativeTask = LoadComparativeAnalysisCachedAsync();
                var advancedTask = LoadAdvancedMetricsCachedAsync();

                await Task.WhenAll(allTask, metricsTask, projectionsTask, trendsTask, comparativeTask, advancedTask, advancedTask);

                var all = await allTask;
                AllTransactions = all;
                var summary = CalculateSummary(all);
                var recent = all.OrderByDescending(t => t.Date).Take(10).ToList();

                Summary = summary;
                RecentTransactions = recent;
                TotalTransactions = all.Count;
                FilteredTransactions = all.OrderByDescending(t => t.Date).Take(20).ToList();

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

                var metrics = await metricsTask;
                await ApplyMetricsAsync(metrics);

                await Task.WhenAll(
                    LoadChartsAsync(all),
                    projectionsTask,
                    trendsTask,
                    comparativeTask,
                    advancedTask
                );

                var cachedData = new DashboardCachedData
                {
                    Summary = Summary,
                    RecentTransactions = RecentTransactions,
                    TotalTransactions = TotalTransactions,
                    HealthScore = HealthScore,
                    SavingsRate = SavingsRate,
                    FireProgressCurrent = FireProgressCurrent,
                    FireProgressTarget = FireProgressTarget,
                    FireProgressPercentage = FireProgressPercentage,
                    UncategorizedCount = UncategorizedCount,
                    WealthOSRecommendation = WealthOSRecommendation,
                    ProjectedBalance6M = ProjectedBalance6M,
                    ProjectedBalance12M = ProjectedBalance12M,
                    IncomeTrend3M = IncomeTrend3M,
                    ExpenseTrend3M = ExpenseTrend3M,
                    SavingsTrend3M = SavingsTrend3M,
                    IncomeChangeMoM = IncomeChangeMoM,
                    ExpenseChangeMoM = ExpenseChangeMoM,
                    SavingsChangeMoM = SavingsChangeMoM,
                    NetWorth = NetWorth,
                    DebtToIncomeRatio = DebtToIncomeRatio,
                    FinancialIndependenceRatio = FinancialIndependenceRatio,
                    DataQualityScore = DataQualityScore,
                    LoadedAt = DateTime.Now
                };

                _cache.Set(cacheKey, cachedData, TimeSpan.FromMinutes(5));
                _loadingFlags.TryRemove("refresh", out _);
            }
            catch (Exception ex)
            {
                QuickStatsText = "No se pudieron cargar las estadísticas.";
                Debug.WriteLine($"Error al cargar estadísticas: {ex.Message}");
            }
        }

        private void ApplyCachedData(DashboardCachedData data)
        {
            Summary = data.Summary;
            RecentTransactions = data.RecentTransactions;
            TotalTransactions = data.TotalTransactions;
            FilteredTransactions = data.RecentTransactions;
            HealthScore = data.HealthScore;
            SavingsRate = data.SavingsRate;
            FireProgressCurrent = data.FireProgressCurrent;
            FireProgressTarget = data.FireProgressTarget;
            FireProgressPercentage = data.FireProgressPercentage;
            UncategorizedCount = data.UncategorizedCount;
            WealthOSRecommendation = data.WealthOSRecommendation;
            ProjectedBalance6M = data.ProjectedBalance6M;
            ProjectedBalance12M = data.ProjectedBalance12M;
            IncomeTrend3M = data.IncomeTrend3M;
            ExpenseTrend3M = data.ExpenseTrend3M;
            SavingsTrend3M = data.SavingsTrend3M;
            IncomeChangeMoM = data.IncomeChangeMoM;
            ExpenseChangeMoM = data.ExpenseChangeMoM;
            SavingsChangeMoM = data.SavingsChangeMoM;
            NetWorth = data.NetWorth;
            DebtToIncomeRatio = data.DebtToIncomeRatio;
            FinancialIndependenceRatio = data.FinancialIndependenceRatio;
            DataQualityScore = data.DataQualityScore;

            if (Summary.TransactionCount == 0)
            {
                QuickStatsText = "No hay datos para mostrar.";
            }
            else
            {
                QuickStatsText = $@"📊 Resumen Rápido (cacheado)
- Transacciones: {TotalTransactions}
- Ingresos Mes: €{Summary.MonthlyIncome:N2}
- Gastos Mes: €{Summary.MonthlyExpenses:N2}
- Ahorro Neto: €{Summary.MonthlySavings:N2}";
            }
        }

        private async Task<WealthOSMetricsData> LoadWealthOSMetricsCachedAsync()
        {
            return await _cache.GetOrCreateAsync("metrics", async () =>
            {
                var all = await TransactionPersistence.LoadTransactionsAsync();
                var metrics = new WealthOSMetricsData
                {
                    HealthScore = await _analyticsService.CalculateFinancialHealthScoreAsync(),
                    SavingsRate = await _analyticsService.CalculateSavingsRateAsync(),
                    UncategorizedCount = all.Count(t => string.IsNullOrEmpty(t.Category) || t.Category == "Sin categoría" || t.Category == "Sin Clasificar"),
                    TotalTransactions = all.Count
                };
                return metrics;
            }, TimeSpan.FromMinutes(2));
        }

        private async Task<ProjectionData> LoadProjectionsCachedAsync()
        {
            return await _cache.GetOrCreateAsync("projections", async () =>
            {
                var projection6M = await _financialService.GetFinancialProjectionAsync(6);
                var projection12M = await _financialService.GetFinancialProjectionAsync(12);
                var monthlyProjections = await _financialService.GetMonthlyProjectionsAsync(12);

                return new ProjectionData
                {
                    ProjectedBalance6M = projection6M.ProjectedBalance,
                    ProjectedBalance12M = projection12M.ProjectedBalance,
                    ProjectedIncome6M = projection6M.ProjectedIncome,
                    ProjectedIncome12M = projection12M.ProjectedIncome,
                    ProjectedExpenses6M = projection6M.ProjectedExpenses,
                    ProjectedExpenses12M = projection12M.ProjectedExpenses,
                    ProjectedSavings6M = projection6M.ProjectedMonthlySavings,
                    ProjectedSavings12M = projection12M.ProjectedMonthlySavings,
                    MonthlyProjections = monthlyProjections,
                    ProjectionText6M = $"€{projection6M.ProjectedBalance:N0} (con {projection6M.GrowthPercentage:F1}% crecimiento)",
                    ProjectionText12M = $"€{projection12M.ProjectedBalance:N0} (con {projection12M.GrowthPercentage:F1}% crecimiento)"
                };
            }, TimeSpan.FromMinutes(5));
        }

        private async Task<TrendData> LoadTrendsCachedAsync()
        {
            return await _cache.GetOrCreateAsync("trends", async () =>
            {
                var trends = await _analyticsService.GetTrendAnalysisAsync(12);

                return new TrendData
                {
                    HasEnoughData = trends.HasEnoughData,
                    IncomeTrend3M = trends.IncomeTrend3M,
                    IncomeTrend6M = trends.IncomeTrend6M,
                    IncomeTrend12M = trends.IncomeTrend12M,
                    IncomeTrendDirection = trends.IncomeTrendDirection,
                    ExpenseTrend3M = trends.ExpenseTrend3M,
                    ExpenseTrend6M = trends.ExpenseTrend6M,
                    ExpenseTrend12M = trends.ExpenseTrend12M,
                    ExpenseTrendDirection = trends.ExpenseTrendDirection,
                    SavingsTrend3M = trends.SavingsTrend3M,
                    SavingsTrend6M = trends.SavingsTrend6M,
                    SavingsTrend12M = trends.SavingsTrend12M,
                    SavingsTrendDirection = trends.SavingsTrendDirection,
                    IncomeVolatility = trends.IncomeVolatility,
                    ExpenseVolatility = trends.ExpenseVolatility,
                    SavingsConsistency = trends.SavingsConsistency
                };
            }, TimeSpan.FromMinutes(5));
        }

        private async Task<ComparativeData> LoadComparativeAnalysisCachedAsync()
        {
            return await _cache.GetOrCreateAsync("comparative", async () =>
            {
                var comparative = await _analyticsService.GetComparativeAnalysisAsync();

                return new ComparativeData
                {
                    HasEnoughData = comparative.HasEnoughData,
                    TotalMonths = comparative.TotalMonths,
                    IncomeChangeMoM = comparative.IncomeChangeMoM,
                    ExpenseChangeMoM = comparative.ExpenseChangeMoM,
                    SavingsChangeMoM = comparative.SavingsChangeMoM,
                    IncomeChangeYoY = comparative.IncomeChangeYoY,
                    ExpenseChangeYoY = comparative.ExpenseChangeYoY,
                    SavingsChangeYoY = comparative.SavingsChangeYoY,
                    IncomeVsAvg3M = comparative.IncomeVsAvg3M,
                    IncomeVsAvg6M = comparative.IncomeVsAvg6M,
                    ExpenseVsAvg3M = comparative.ExpenseVsAvg3M,
                    ExpenseVsAvg6M = comparative.ExpenseVsAvg6M,
                    IncomeRankThisMonth = comparative.IncomeRankThisMonth,
                    ExpenseRankThisMonth = comparative.ExpenseRankThisMonth,
                    SavingsRankThisMonth = comparative.SavingsRankThisMonth
                };
            }, TimeSpan.FromMinutes(5));
        }

        private async Task<AdvancedMetricsData> LoadAdvancedMetricsCachedAsync()
        {
            return await _cache.GetOrCreateAsync("advanced", async () =>
            {
                var completeSummary = await _financialService.GetCompleteFinancialSummaryAsync();

                return new AdvancedMetricsData
                {
                    NetWorth = completeSummary.NetWorth,
                    DebtToIncomeRatio = completeSummary.DebtToIncomeRatio,
                    FinancialIndependenceRatio = completeSummary.FinancialIndependenceRatio,
                    SavingsRateGapToTarget = completeSummary.SavingsRateGapToTarget,
                    DataQualityScore = completeSummary.DataQualityScore
                };
            }, TimeSpan.FromMinutes(5));
        }

        private async Task ApplyMetricsAsync(WealthOSMetricsData metrics)
        {
            HealthScore = metrics.HealthScore;
            HealthScoreStatus = GetHealthScoreStatus(HealthScore);
            SavingsRate = metrics.SavingsRate;
            UpdateSavingsRateDisplay();
            UncategorizedCount = metrics.UncategorizedCount;
            CalculateFireProgress(await TransactionPersistence.LoadTransactionsAsync());
            GenerateWealthOSRecommendation();
        }

        private async Task LoadChartsAsync(List<Transaction> all)
        {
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

        private static string GetHealthScoreStatus(int score)
        {
            return score switch
            {
                >= 80 => "Excelente estado financiero",
                >= 60 => "Buen estado financiero",
                >= 40 => "Estable, mejorable",
                >= 20 => "Necesita atención",
                _ => "Crítico - Requiere acción inmediata"
            };
        }

        private void UpdateSavingsRateDisplay()
        {
            SavingsRateColor = SavingsRate switch
            {
                >= 50 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")), // Green
                >= 20 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")), // Blue
                >= 10 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")), // Yellow
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")) // Red
            };

            SavingsRateRecommendation = SavingsRate switch
            {
                >= 50 => "🏆 Excelente! Estás en camino al FIRE",
                >= 20 => "✅ Buena tasa de ahorro. Objetivo: 50%+",
                >= 10 => "⚠️ Ahorro bajo. Revisa gastos innecesarios.",
                _ => "🚨 Crítico. Ahorra al menos 20% para FIRE."
            };
        }

        private void CalculateFireProgress(List<Transaction> transactions)
        {
            var totalSavings = transactions
                .Where(t => t.IsIncome)
                .Sum(t => t.Amount) - transactions.Where(t => !t.IsIncome).Sum(t => Math.Abs(t.Amount));

            FireProgressCurrent = totalSavings;
            FireProgressPercentage = FireProgressTarget > 0 
                ? (double)(FireProgressCurrent / FireProgressTarget * 100)
                : 0;

            GoalProgressText = $"Meta: €{FireProgressCurrent:N0} / €{FireProgressTarget:N0}";
            GoalProgressPercentage = FireProgressPercentage;
        }

        private void CalculateUncategorized(List<Transaction> transactions)
        {
            UncategorizedCount = transactions.Count(t => 
                string.IsNullOrEmpty(t.Category) || 
                t.Category == "Sin categoría" ||
                t.Category == "Sin Clasificar");

            UncategorizedColor = UncategorizedCount switch
            {
                0 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")), // Green
                <= 5 => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")), // Yellow
                _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")) // Red
            };
        }

        private void GenerateWealthOSRecommendation()
        {
            var recommendations = new List<string>();

            // Módulo 1: Diagnóstico Inicial
            if (HealthScore < 40)
            {
                recommendations.Add("📊 Realiza un diagnóstico financiero completo (Módulo 1)");
            }

            // Módulo 2: Cash Flow
            if (SavingsRate < 20)
            {
                recommendations.Add("💰 Tu tasa de ahorro está por debajo del 20%. Revisa gastos innecesarios (Módulo 2)");
            }
            else if (SavingsRate >= 50)
            {
                recommendations.Add("🔥 ¡Excelente! Tu tasa de ahorro está en nivel FIRE. Mantén la disciplina");
            }

            // Módulo 9: Resiliencia
            if (UncategorizedCount > 0)
            {
                recommendations.Add($"⚠️ Tienes {UncategorizedCount} transacciones sin categorizar. Clasifícalas para mejor análisis");
            }

            // Recomendaciones basadas en tendencias (NUEVO)
            if (SavingsTrend3M < -10)
            {
                recommendations.Add("📉 Tu ahorro está decayendo. Identifica los gastos que han aumentado");
            }
            else if (SavingsTrend3M > 10)
            {
                recommendations.Add("📈 ¡Gran trabajo! Tu ahorro está mejorando consistentemente");
            }

            // Recomendaciones FIRE (NUEVO)
            if (YearsToFire < 999 && YearsToFire > 0)
            {
                recommendations.Add($"🔥 Proyección FIRE: {YearsToFire:F1} años para independencia financiera");
            }

            // Default recommendation
            if (recommendations.Count == 0)
            {
                recommendations.Add("✅ Tus finanzas están en buen estado. Revisa el Módulo 5 para estrategias de inversión");
            }

            WealthOSRecommendation = string.Join("\n", recommendations);
        }

        private static Brush GetTrendColor(double trend)
        {
            if (trend > 5)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")); // Green - positivo
            if (trend < -5)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")); // Red - negativo
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6b7280")); // Gray - estable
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

        #region Public Calculation Methods for Testing

        public double CalculateDebtToIncomeRatio(decimal monthlyIncome, decimal monthlyDebt)
        {
            if (monthlyIncome <= 0) return 0;
            return (double)(monthlyDebt / monthlyIncome);
        }

        public double CalculateSavingsRate(decimal income, decimal expenses)
        {
            if (income <= 0) return 0;
            return (double)((income - expenses) / income) * 100;
        }

        public int CalculateHealthScore(double savingsRate, double debtToAssetRatio)
        {
            int score = 0;
            if (savingsRate > 0) score += 30;
            if (savingsRate > 10) score += 20;
            if (savingsRate > 20) score += 20;
            if (savingsRate > 50) score += 30;
            return Math.Min(100, score);
        }

        public double CalculateFireProgressPercentage(decimal current, decimal target)
        {
            if (target <= 0) return 0;
            return (double)(current / target * 100);
        }

        public int CalculateUncategorizedCount(List<Transaction> transactions)
        {
            return transactions.Count(t =>
                string.IsNullOrEmpty(t.Category) ||
                t.Category == "Sin categoría" ||
                t.Category == "Sin Clasificar");
        }

        #endregion
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Action<object> _executeWithParam;

        public RelayCommand(Action execute) => _execute = execute;

        public RelayCommand(Action<object> executeWithParam)
        {
            _executeWithParam = executeWithParam;
        }

        public bool CanExecute(object parameter) => true;

        public void Execute(object parameter)
        {
            _execute?.Invoke();
            _executeWithParam?.Invoke(parameter);
        }

        public event EventHandler CanExecuteChanged;
    }

    public class DashboardCachedData
    {
        public FinancialSummary Summary { get; set; } = new();
        public List<Transaction> RecentTransactions { get; set; } = new();
        public int TotalTransactions { get; set; }
        public int HealthScore { get; set; }
        public decimal SavingsRate { get; set; }
        public decimal FireProgressCurrent { get; set; }
        public decimal FireProgressTarget { get; set; }
        public double FireProgressPercentage { get; set; }
        public int UncategorizedCount { get; set; }
        public string WealthOSRecommendation { get; set; } = "";
        public double ProjectedBalance6M { get; set; }
        public double ProjectedBalance12M { get; set; }
        public double IncomeTrend3M { get; set; }
        public double ExpenseTrend3M { get; set; }
        public double SavingsTrend3M { get; set; }
        public double IncomeChangeMoM { get; set; }
        public double ExpenseChangeMoM { get; set; }
        public double SavingsChangeMoM { get; set; }
        public double NetWorth { get; set; }
        public double DebtToIncomeRatio { get; set; }
        public double FinancialIndependenceRatio { get; set; }
        public int DataQualityScore { get; set; }
        public DateTime LoadedAt { get; set; }
    }

    public class WealthOSMetricsData
    {
        public int HealthScore { get; set; }
        public decimal SavingsRate { get; set; }
        public int UncategorizedCount { get; set; }
        public int TotalTransactions { get; set; }
    }

    public class ProjectionData
    {
        public double ProjectedBalance6M { get; set; }
        public double ProjectedBalance12M { get; set; }
        public double ProjectedIncome6M { get; set; }
        public double ProjectedIncome12M { get; set; }
        public double ProjectedExpenses6M { get; set; }
        public double ProjectedExpenses12M { get; set; }
        public double ProjectedSavings6M { get; set; }
        public double ProjectedSavings12M { get; set; }
        public List<MonthlyProjection> MonthlyProjections { get; set; } = new();
        public string ProjectionText6M { get; set; } = "";
        public string ProjectionText12M { get; set; } = "";
    }

    public class TrendData
    {
        public bool HasEnoughData { get; set; }
        public double IncomeTrend3M { get; set; }
        public double IncomeTrend6M { get; set; }
        public double IncomeTrend12M { get; set; }
        public string IncomeTrendDirection { get; set; } = "Estable";
        public double ExpenseTrend3M { get; set; }
        public double ExpenseTrend6M { get; set; }
        public double ExpenseTrend12M { get; set; }
        public string ExpenseTrendDirection { get; set; } = "Estable";
        public double SavingsTrend3M { get; set; }
        public double SavingsTrend6M { get; set; }
        public double SavingsTrend12M { get; set; }
        public string SavingsTrendDirection { get; set; } = "Estable";
        public double IncomeVolatility { get; set; }
        public double ExpenseVolatility { get; set; }
        public double SavingsConsistency { get; set; }
    }

    public class ComparativeData
    {
        public bool HasEnoughData { get; set; }
        public int TotalMonths { get; set; }
        public double IncomeChangeMoM { get; set; }
        public double ExpenseChangeMoM { get; set; }
        public double SavingsChangeMoM { get; set; }
        public double IncomeChangeYoY { get; set; }
        public double ExpenseChangeYoY { get; set; }
        public double SavingsChangeYoY { get; set; }
        public double IncomeVsAvg3M { get; set; }
        public double IncomeVsAvg6M { get; set; }
        public double ExpenseVsAvg3M { get; set; }
        public double ExpenseVsAvg6M { get; set; }
        public int IncomeRankThisMonth { get; set; }
        public int ExpenseRankThisMonth { get; set; }
        public int SavingsRankThisMonth { get; set; }
    }

    public class AdvancedMetricsData
    {
        public double NetWorth { get; set; }
        public double DebtToIncomeRatio { get; set; }
        public double FinancialIndependenceRatio { get; set; }
        public double SavingsRateGapToTarget { get; set; }
        public int DataQualityScore { get; set; }
    }
}