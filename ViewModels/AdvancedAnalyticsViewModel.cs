using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanzasPersonal.ViewModels
{
    public partial class AdvancedAnalyticsViewModel : ObservableObject
    {
        private readonly AdvancedAnalyticsService _service;
        private readonly SqliteDataService _dataService;

        [ObservableProperty] private ScenarioConfig _scenarioConfig = new();
        [ObservableProperty] private FireMonteCarloConfig _fireConfig = new();
        [ObservableProperty] private FireSimulationResult _fireResult = new();
        [ObservableProperty] private string _statusMessage = "Listo para simular";
        [ObservableProperty] private bool _isBusy;

        // Charts
        [ObservableProperty] private ISeries[] _predictionSeries = Array.Empty<ISeries>();
        [ObservableProperty] private ISeries[] _fireSeries = Array.Empty<ISeries>();
        [ObservableProperty] private Axis[] _dateAxis = Array.Empty<Axis>();

        public AdvancedAnalyticsViewModel()
        {
            _dataService = new SqliteDataService();
            _service = new AdvancedAnalyticsService(_dataService);
            
            // Initialize defaults
            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            var summary = await _dataService.GetFinancialSummaryAsync();
            FireConfig.CurrentPortfolio = summary.TotalBalance;
            FireConfig.AnnualSavings = summary.MonthlySavings * 12;
            
            await RunPredictionAsync();
        }

        [RelayCommand]
        public async Task RunPredictionAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = "Calculando proyecciones...";

                // 1. Forecast (ARIMA-like)
                var predictions = await _service.PredictCashFlowAsync(12);
                
                // 2. What-If Scenario
                var scenario = await _service.RunWhatIfScenarioAsync(ScenarioConfig);

                // Update Charts
                PredictionSeries = new ISeries[]
                {
                    new LineSeries<double>
                    {
                        Name = "Tendencia Base",
                        Values = predictions.Select(p => p.Value).ToArray(),
                        Stroke = new SolidColorPaint(SKColors.CornflowerBlue) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 0
                    },
                    new LineSeries<double>
                    {
                        Name = $"Escenario: {ScenarioConfig.Name}",
                        Values = scenario.NetWorthTrajectory.Take(12).Select(p => p.Value).ToArray(), // Align length for demo
                        Stroke = new SolidColorPaint(SKColors.MediumPurple) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 0
                    }
                };

                StatusMessage = "Proyecciones actualizadas";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        public async Task RunFireSimulationAsync()
        {
            IsBusy = true;
            StatusMessage = "Ejecutando Monte Carlo...";
            
            await Task.Run(() =>
            {
                FireResult = _service.RunFireMonteCarlo(FireConfig);
            });

            FireSeries = new ISeries[]
            {
                new LineSeries<double> { Name = "Optimista (90%)", Values = FireResult.OptimisticPath, Stroke = new SolidColorPaint(SKColors.LightGreen), Fill = null, GeometrySize = 0 },
                new LineSeries<double> { Name = "Mediana", Values = FireResult.MedianPath, Stroke = new SolidColorPaint(SKColors.White) { StrokeThickness = 3 }, Fill = null, GeometrySize = 0 },
                new LineSeries<double> { Name = "Pesimista (10%)", Values = FireResult.PessimisticPath, Stroke = new SolidColorPaint(SKColors.IndianRed), Fill = null, GeometrySize = 0 }
            };

            DateAxis = new Axis[] { new Axis { Name = "Años Futuros", Labels = Enumerable.Range(0, FireConfig.Years + 1).Select(y => y.ToString()).ToArray() } };

            StatusMessage = $"Simulación completada. Éxito: {FireResult.SuccessRate:F1}%";
            IsBusy = false;
        }
    }
}