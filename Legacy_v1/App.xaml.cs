using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Core.ViewModels;
using GemKBHarvester.Infrastructure.Configuration;
using GemKBHarvester.Infrastructure.Logging;
using GemKBHarvester.Infrastructure.Data;

namespace GemKBHarvester
{
    public partial class App : Application
    {
        public static IServiceProvider? ServiceProvider { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);

            ServiceProvider = serviceCollection.BuildServiceProvider();

            // Ensure database is created
            using (var scope = ServiceProvider.CreateScope())
            {
                var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
                auditService.LogAudit("Application Start", Environment.UserName, "GemKB Harvester version 1.0 started.");

                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.EnsureCreated();
            }

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();

            base.OnStartup(e);
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Settings
            var settingsService = new SettingsService();
            services.AddSingleton<ISettingsService>(settingsService);

            // Logging
            services.AddSingleton<IAuditService, AuditService>();

            // Data Persistence
            var connectionString = settingsService.Settings.Database.ConnectionString;
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));

            services.AddSingleton<IEncryptionService>(sp => 
                new EncryptionService(settingsService.Settings.Database.EncryptionKey));

            // Core Logic & Services
            services.AddScoped<IFinancialTransactionService, GemKBHarvester.Services.FinancialTransactionService>();
            services.AddScoped<IFileManagementService, GemKBHarvester.Services.FileManagementService>();
            services.AddHttpClient<IAIService, GemKBHarvester.Services.OllamaAIService>();
            services.AddScoped<IExtractionService, GemKBHarvester.Services.ExtractionService>();
            services.AddScoped<IAdvisorService, GemKBHarvester.Services.AdvisorService>();
            services.AddScoped<ISecurityService, GemKBHarvester.Infrastructure.Security.SecurityService>();
            services.AddScoped<ISystemHealthService, GemKBHarvester.Infrastructure.Security.SystemHealthService>();

            // ViewModels
            services.AddTransient<MainViewModel>();
            services.AddTransient<DashboardViewModel>();
            services.AddTransient<MainWindowViewModel>();

            // Windows
            services.AddTransient<MainWindow>();
        }
    }
}