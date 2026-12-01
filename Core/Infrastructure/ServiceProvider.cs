using System;
using Microsoft.Extensions.DependencyInjection;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Core.Infrastructure
{
    public static class ServiceProvider
    {
        public static IServiceProvider? Services { get; set; }

        public static void ConfigureServices(IServiceCollection services)
        {
            // Register core services with their interfaces (Fase 3 - Interfaces)
            services.AddScoped<ITransactionService, TransactionService>();
            services.AddScoped<IExcelImporter, ExcelImporter>();
            services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
            services.AddScoped<IFinancialEngine, FinancialEngine>();
            services.AddScoped<BackupService>();
            services.AddScoped<SystemMonitorService>();
            
            // TODO: Completar registro de otros servicios en Fase 3
            // services.AddScoped<IBackupService, BackupService>();
            // services.AddScoped<IMonitoringService, SystemMonitorService>();
            // services.AddScoped<IAnalyticsService, AnalyticsService>();
            // services.AddScoped<IFinancialDataService, FinancialDataService>();
            // services.AddScoped<IExcelService, ExcelService>();
        }
    }
}
