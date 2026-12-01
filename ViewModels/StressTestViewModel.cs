using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.ViewModels
{
    public partial class StressTestViewModel : ObservableObject
    {
        private readonly StressTestService _service;

        [ObservableProperty]
        private StressTestResult _result = new();

        [ObservableProperty]
        private string _statusMessage = "Listo";

        [ObservableProperty]
        private bool _isLoading = false;

        public StressTestViewModel()
        {
            var dataService = new SqliteDataService();
            var financialService = new FinancialDataService(dataService);
            _service = new StressTestService(financialService);
        }

        public async Task LoadDataAsync()
        {
            await RunTestAsync();
        }

        [RelayCommand]
        public async Task RunTestAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "Simulando escenarios...";
                Result = await _service.RunStressTestAsync();
                StatusMessage = "Análisis completado";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
            }
            finally { IsLoading = false; }
        }
    }
}