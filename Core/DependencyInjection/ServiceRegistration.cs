using Microsoft.Extensions.DependencyInjection;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Services;
using FinanzasPersonal.ViewModels;
using System;

namespace FinanzasPersonal.Core.DependencyInjection
{
    /// <summary>
    /// Configuración del contenedor de Dependency Injection.
    /// Registra todos los servicios, ViewModels y dependencias del sistema.
    /// </summary>
    public static class ServiceRegistration
    {
        /// <summary>
        /// Configura y registra todos los servicios en el contenedor DI.
        /// </summary>
        public static IServiceCollection ConfigureServices(this IServiceCollection services)
        {
            // NIVEL 1: Servicios Base (Singleton - instancia única por aplicación)
            RegisterBaseServices(services);
            
            // NIVEL 2: Servicios de Datos (Scoped - instancia por scope/ventana)
            RegisterDataServices(services);
            
            // NIVEL 3: Servicios de Negocio/Análisis (Scoped)
            RegisterBusinessServices(services);
            
            // NIVEL 4: Servicios de Alto Nivel (Scoped)
            RegisterHighLevelServices(services);
            
            // NIVEL 5: ViewModels (Transient - nueva instancia cada vez)
            RegisterViewModels(services);
            
            // NIVEL 6: Utilidades y Factories
            RegisterFactories(services);

            return services;
        }

        /// <summary>
        /// Registra servicios base sin dependencias complejas.
        /// </summary>
        private static void RegisterBaseServices(IServiceCollection services)
        {
            // Servicios Singleton (persisten durante toda la aplicación)
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IAlertService, AlertService>();
            services.AddSingleton<ICsvImportService, CsvImportService>();
            services.AddSingleton<IReportSchedulerService, ReportSchedulerService>();
            services.AddSingleton<IDashboardCache, DashboardCache>();
            services.AddSingleton<IChartService, ChartService>();
            services.AddSingleton<IModuleManager, ModuleManager>();
        }

        /// <summary>
        /// Registra servicios de acceso a datos.
        /// </summary>
        private static void RegisterDataServices(IServiceCollection services)
        {
            // Data Service - Scoped porque mantiene conexiones/estado
            services.AddScoped<ITransactionService, SqliteDataService>();
            services.AddScoped<IAssetLiabilityService, SqliteDataService>();
            
            // Services que dependen de data service
            services.AddScoped<IFinancialDataService, FinancialDataService>();
            services.AddScoped<IBankImportService, BankImportService>();
            services.AddScoped<ILocalP2pService, LocalP2pService>();
            services.AddScoped<IFinancialContextService>(provider =>
            {
                var financialService = provider.GetRequiredService<IFinancialDataService>();
                var dataService = provider.GetRequiredService<ITransactionService>();
                return new FinancialContextService(financialService, dataService);
            });
        }

        /// <summary>
        /// Registra servicios de lógica de negocio y análisis.
        /// </summary>
        private static void RegisterBusinessServices(IServiceCollection services)
        {
            // Analytics Service
            services.AddScoped<IAnalyticsService>(provider =>
            {
                var financialService = provider.GetRequiredService<IFinancialDataService>();
                return new AnalyticsService(financialService);
            });

            // Specialized Analysis Services
            services.AddScoped<IStressTestService>(provider =>
            {
                var financialService = provider.GetRequiredService<IFinancialDataService>();
                return new StressTestService(financialService);
            });

            services.AddScoped<IAssetAllocationService>(provider =>
            {
                var dataService = provider.GetRequiredService<ITransactionService>();
                return new AssetAllocationService(dataService);
            });

            services.AddScoped<IRiskAssessmentService>(provider =>
            {
                var dataService = provider.GetRequiredService<ITransactionService>();
                return new RiskAssessmentService(dataService);
            });

            services.AddScoped<ITaxOptimizationService>(provider =>
            {
                var dataService = provider.GetRequiredService<ITransactionService>();
                var financialService = provider.GetRequiredService<IFinancialDataService>();
                return new TaxOptimizationService(dataService, financialService);
            });
        }

        /// <summary>
        /// Registra servicios de alto nivel que coordinan otros servicios.
        /// </summary>
        private static void RegisterHighLevelServices(IServiceCollection services)
        {
            // WealthOS Service - Coordinador principal
            services.AddScoped<IWealthOSService>(provider =>
            {
                var dataService = provider.GetRequiredService<ITransactionService>();
                var assetService = provider.GetRequiredService<IAssetAllocationService>();
                var taxService = provider.GetRequiredService<ITaxOptimizationService>();
                var stressService = provider.GetRequiredService<IStressTestService>();
                var riskService = provider.GetRequiredService<IRiskAssessmentService>();
                
                return new WealthOSService(
                    dataService, assetService, taxService, stressService, riskService);
            });

            // Excel Service
            services.AddScoped<IExcelService, ExcelService>();
        }

        /// <summary>
        /// Registra ViewModels como Transient (nueva instancia cada vez que se solicita).
        /// </summary>
        private static void RegisterViewModels(IServiceCollection services)
        {
            // ViewModels principales
            services.AddTransient<MainWindowViewModel>(provider =>
            {
                return new MainWindowViewModel(
                    provider.GetRequiredService<ITransactionService>(),
                    provider.GetRequiredService<IFinancialDataService>(),
                    provider.GetRequiredService<IAnalyticsService>(),
                    provider.GetRequiredService<IExcelService>(),
                    provider.GetRequiredService<IWealthOSService>(),
                    provider.GetRequiredService<ICsvImportService>(),
                    provider.GetRequiredService<IBankImportService>(),
                    provider.GetRequiredService<ILocalP2pService>(),
                    provider.GetRequiredService<IReportSchedulerService>(),
                    provider.GetRequiredService<IThemeService>(),
                    provider.GetRequiredService<IModuleManager>()
                );
            });

            services.AddTransient<DashboardViewModel>(provider =>
            {
                var dataService = provider.GetRequiredService<ITransactionService>();
                return new DashboardViewModel(
                    provider.GetRequiredService<IChartService>(),
                    provider.GetRequiredService<IFinancialDataService>(),
                    provider.GetRequiredService<IAnalyticsService>(),
                    provider.GetRequiredService<IFinancialContextService>(),
                    provider.GetRequiredService<IDashboardCache>()
                );
            });

            services.AddTransient<TransactionsViewModel>(provider =>
            {
                return new TransactionsViewModel(
                    provider.GetRequiredService<IAlertService>()
                );
            });

            // ViewModels secundarios - usando constructor por defecto
            services.AddTransient<ModeIndicatorViewModel>();
            services.AddTransient<AssetAllocationViewModel>();
            services.AddTransient<TaxOptimizationViewModel>();
            services.AddTransient<StressTestViewModel>();
            services.AddTransient<RiskAssessmentViewModel>();
            services.AddTransient<AdvancedAnalyticsViewModel>();
        }

        /// <summary>
        /// Registra factories para creación dinámica de objetos.
        /// </summary>
        private static void RegisterFactories(IServiceCollection services)
        {
            // Module Factory
            services.AddSingleton<IModuleFactory, ModuleFactory>();
            
            // Service Provider access
            services.AddSingleton<IServiceProvider>(provider => provider);
        }

        /// <summary>
        /// Crea el ServiceProvider configurado.
        /// </summary>
        public static IServiceProvider BuildServiceProvider()
        {
            var services = new ServiceCollection();
            services.ConfigureServices();
            return services.BuildServiceProvider();
        }
    }
}
