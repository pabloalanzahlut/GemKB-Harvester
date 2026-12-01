using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class AssetAllocationViewModel : ObservableObject
    {
        private readonly AssetAllocationService _service;
        
        [ObservableProperty]
        private ObservableCollection<PortfolioAsset> _assets = new();

        [ObservableProperty]
        private PortfolioAnalysis _analysis = new();

        [ObservableProperty]
        private ISeries[] _allocationSeries = Array.Empty<ISeries>();

        [ObservableProperty]
        private ISeries[] _monteCarloSeries = Array.Empty<ISeries>();

        [ObservableProperty]
        private string _statusMessage = "Listo";

        public AssetAllocationViewModel()
        {
            var dataService = new SqliteDataService();
            _service = new AssetAllocationService(dataService);
        }

        public async Task LoadDataAsync()
        {
            try
            {
                var assets = await _service.GetAssetsAsync();
                Assets.Clear();
                foreach (var asset in assets) Assets.Add(asset);

                AnalyzePortfolio();
                StatusMessage = "Datos actualizados";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        private void AnalyzePortfolio()
        {
            Analysis = _service.AnalyzePortfolio(Assets.ToList());
            UpdateCharts();
        }

        private void UpdateCharts()
        {
            var series = Assets.GroupBy(a => a.Type)
                .Select(g => new PieSeries<decimal>
                {
                    Values = new decimal[] { g.Sum(a => a.CurrentValue) },
                    Name = g.Key.ToString(),
                    InnerRadius = 50
                })
                .ToArray();

            AllocationSeries = series;

            // Monte Carlo Chart
            if (Analysis.MonteCarlo != null)
            {
                // Simplificado para visualización: Solo mostramos puntos finales como barras por ahora
                // En una implementación completa usaríamos LineSeries con puntos intermedios
                MonteCarloSeries = new ISeries[]
                {
                    new ColumnSeries<double>
                    {
                        Name = "Pesimista (10%)",
                        Values = Analysis.MonteCarlo.Percentile10.ToArray()
                    },
                    new ColumnSeries<double>
                    {
                        Name = "Esperado (50%)",
                        Values = Analysis.MonteCarlo.Percentile50.ToArray()
                    },
                    new ColumnSeries<double>
                    {
                        Name = "Optimista (90%)",
                        Values = Analysis.MonteCarlo.Percentile90.ToArray()
                    }
                };
            }
        }

        [RelayCommand]
        public async Task AddAsset()
        {
            // Simulación de diálogo de agregar (en producción usar DialogService)
            var newAsset = new PortfolioAsset
            {
                Name = "Nuevo Activo",
                Symbol = "NEW",
                Type = AssetType.ETF,
                CurrentValue = 1000,
                TargetAllocation = 10,
                AcquisitionDate = DateTime.Now
            };

            await _service.AddAssetAsync(newAsset);
            await LoadDataAsync();
        }

        [RelayCommand]
        public async Task DeleteAsset(PortfolioAsset asset)
        {
            if (asset == null) return;
            
            if (MessageBox.Show($"¿Eliminar {asset.Symbol}?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _service.DeleteAssetAsync(asset.Id);
                await LoadDataAsync();
            }
        }
    }
}