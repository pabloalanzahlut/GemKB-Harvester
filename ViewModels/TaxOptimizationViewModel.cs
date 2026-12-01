using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Threading.Tasks;
using System.Windows;

namespace FinanzasPersonal.ViewModels
{
    public partial class TaxOptimizationViewModel : ObservableObject
    {
        private readonly TaxOptimizationService _service;

        [ObservableProperty]
        private TaxProfile _profile = new();

        [ObservableProperty]
        private TaxOptimizationResult _result = new();

        [ObservableProperty]
        private string _statusMessage = "Listo";

        public TaxOptimizationViewModel()
        {
            var dataService = new SqliteDataService();
            var financialService = new FinancialDataService(dataService);
            _service = new TaxOptimizationService(dataService, financialService);
        }

        public async Task LoadDataAsync()
        {
            try
            {
                Profile = await _service.GetProfileAsync();
                await AnalyzeAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task AnalyzeAsync()
        {
            try
            {
                StatusMessage = "Analizando...";
                Result = await _service.AnalyzeTaxSituationAsync();
                StatusMessage = "Análisis completado";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error en análisis: {ex.Message}";
            }
        }

        [RelayCommand]
        public async Task SaveProfileAsync()
        {
            await _service.SaveProfileAsync(Profile);
            await AnalyzeAsync();
        }
    }
}