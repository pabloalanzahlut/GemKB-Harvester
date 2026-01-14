using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GemKBHarvester.Core.Interfaces;

namespace GemKBHarvester.Core.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly ISettingsService _settingsService;
        private readonly IAuditService _auditService;
        private readonly IFinancialTransactionService _transactionService;
        private readonly IFileManagementService _fileService;
        private readonly IAIService _aiService;
        private readonly IExtractionService _extractionService;
        private readonly ISecurityService _securityService;
        private readonly ISystemHealthService _healthService;

        [ObservableProperty]
        private string _statusText = "Listo";

        [ObservableProperty]
        private string _healthStatusMessage = "System Healthy";

        [ObservableProperty]
        private bool _isSystemHealthy = true;

        [ObservableProperty]
        private bool _isProcessing = false;

        public MainViewModel(
            ISettingsService settingsService, 
            IAuditService auditService,
            IFinancialTransactionService transactionService,
            IFileManagementService fileService,
            IAIService aiService,
            IExtractionService extractionService,
            ISecurityService securityService,
            ISystemHealthService healthService)
        {
            _settingsService = settingsService;
            _auditService = auditService;
            _transactionService = transactionService;
            _fileService = fileService;
            _aiService = aiService;
            _extractionService = extractionService;
            _securityService = securityService;
            _healthService = healthService;
            
            _auditService.LogInformation("Aplicación iniciada. ViewModel principal cargado con servicios de lógica de seguridad.");
            RunInitialHealthCheck();
        }

        private async void RunInitialHealthCheck()
        {
            await ExecuteHealthCheck();
        }

        [RelayCommand]
        public async Task ExecuteHealthCheck()
        {
            IsProcessing = true;
            try
            {
                var report = await _healthService.RunFullHealthCheckAsync();
                IsSystemHealthy = report.IsHealthy;
                HealthStatusMessage = report.IsHealthy ? "System Healthy" : "Issues Detected";
                
                if (!report.IsHealthy)
                {
                    _auditService.LogWarning($"Health Check found problems: {string.Join(", ", report.Findings)}");
                }
            }
            catch (Exception ex)
            {
                _auditService.LogError("Health check failed", ex);
            }
            finally
            {
                IsProcessing = false;
            }
        }

        [RelayCommand]
        public async Task ExecutePanic()
        {
            _auditService.LogWarning("Panic command triggered.");
            IsProcessing = true;
            try
            {
                var backupPath = await _securityService.ExecutePanicAsync();
                await _securityService.PerformDataWipeAsync();
                
                _auditService.LogAudit("Panic Execution Complete", Environment.UserName, $"System secured. Backup at: {backupPath}");
                StatusText = "SISTEMA ASEGURADO - BACKUP CREADO";
                HealthStatusMessage = "SYSTEM SECURED / DATA WIPED";
            }
            catch (Exception ex)
            {
                _auditService.LogError("Panic execution failed!", ex);
                StatusText = "ERROR DURANTE PROTOCOLO DE PÁNICO";
            }
            finally
            {
                IsProcessing = false;
            }
        }
    }
}
