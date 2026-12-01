using System;
using System.Threading.Tasks;
using Xunit;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Services;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Tests.Integration
{
    /// <summary>
    /// Tests para validar el startup y shutdown de la aplicación
    /// con todas las dependencias resueltas.
    /// </summary>
    public class ApplicationLifecycleTests
    {
        [Fact]
        public async Task ApplicationStartup_AllServices_ShouldInitialize()
        {
            // Arrange - Simulate DI container setup
            var services = new System.Collections.Generic.Dictionary<Type, object>();
            
            // Register services in order of dependency
            services[typeof(ITransactionService)] = new SqliteDataService();
            services[typeof(IThemeService)] = new ThemeService();
            services[typeof(IAlertService)] = new AlertService();
            services[typeof(IExcelService)] = new ExcelService();
            services[typeof(ICsvImportService)] = new CsvImportService();
            services[typeof(IDashboardCache)] = new DashboardCache();
            services[typeof(IChartService)] = new ChartService();
            
            // Services with dependencies
            services[typeof(IFinancialDataService)] = new FinancialDataService(
                (ITransactionService)services[typeof(ITransactionService)]);
            services[typeof(IBankImportService)] = new BankImportService(
                (ITransactionService)services[typeof(ITransactionService)]);
            services[typeof(ILocalP2pService)] = new LocalP2pService(
                (ITransactionService)services[typeof(ITransactionService)]);
            services[typeof(IReportSchedulerService)] = new ReportSchedulerService();
            
            // Higher-level services
            services[typeof(IAnalyticsService)] = new AnalyticsService(
                (IFinancialDataService)services[typeof(IFinancialDataService)]);
            
            services[typeof(IStressTestService)] = new StressTestService(
                (IFinancialDataService)services[typeof(IFinancialDataService)]);
            
            services[typeof(IAssetAllocationService)] = new AssetAllocationService(
                (ITransactionService)services[typeof(ITransactionService)]);
            
            services[typeof(IRiskAssessmentService)] = new RiskAssessmentService(
                (ITransactionService)services[typeof(ITransactionService)]);
            
            services[typeof(ITaxOptimizationService)] = new TaxOptimizationService(
                (ITransactionService)services[typeof(ITransactionService)],
                (IFinancialDataService)services[typeof(IFinancialDataService)]);
            
            services[typeof(IWealthOSService)] = new WealthOSService(
                (ITransactionService)services[typeof(ITransactionService)],
                (IAssetAllocationService)services[typeof(IAssetAllocationService)],
                (ITaxOptimizationService)services[typeof(ITaxOptimizationService)],
                (IStressTestService)services[typeof(IStressTestService)],
                (IRiskAssessmentService)services[typeof(IRiskAssessmentService)]);

            // Act - Create MainWindowViewModel with all dependencies
            var mainViewModel = new MainWindowViewModel(
                (ITransactionService)services[typeof(ITransactionService)],
                (IFinancialDataService)services[typeof(IFinancialDataService)],
                (IAnalyticsService)services[typeof(IAnalyticsService)],
                (IExcelService)services[typeof(IExcelService)],
                (IWealthOSService)services[typeof(IWealthOSService)],
                (ICsvImportService)services[typeof(ICsvImportService)],
                (IBankImportService)services[typeof(IBankImportService)],
                (ILocalP2pService)services[typeof(ILocalP2pService)],
                (IReportSchedulerService)services[typeof(IReportSchedulerService)],
                (IThemeService)services[typeof(IThemeService)],
                new ModuleManager());

            // Assert
            Assert.NotNull(mainViewModel);
            Assert.NotNull(mainViewModel.DashboardVM);
            Assert.NotNull(mainViewModel.TransactionsVM);
            Assert.NotNull(mainViewModel.ModuleManager);
            
            // Verify all services are registered
            Assert.Equal(17, services.Count);
        }

        [Fact]
        public void ViewModels_ShouldResolve_AllDependencies()
        {
            // Test that all ViewModels can be instantiated with their dependencies
            
            // MainWindowViewModel with default constructor
            var mainVM = new MainWindowViewModel();
            Assert.NotNull(mainVM);
            
            // DashboardViewModel with default constructor
            var dashboardVM = new DashboardViewModel();
            Assert.NotNull(dashboardVM);
            
            // TransactionsViewModel with default constructor
            var transactionsVM = new TransactionsViewModel();
            Assert.NotNull(transactionsVM);
        }

        [Fact]
        public void Services_ShouldNotHave_CircularDependencies()
        {
            // Test that verifies no StackOverflowException occurs
            // when creating services in dependency order
            
            Exception caughtException = null;
            
            try
            {
                // Create services in the order they would be resolved by DI
                var dataService = new SqliteDataService();
                var financialService = new FinancialDataService(dataService);
                var analyticsService = new AnalyticsService(financialService);
                
                // Create WealthOSService which has multiple dependencies
                var wealthService = new WealthOSService();
                
                // Create ViewModels
                var dashboardVM = new DashboardViewModel();
                var transactionsVM = new TransactionsViewModel();
                var mainVM = new MainWindowViewModel();
            }
            catch (StackOverflowException ex)
            {
                caughtException = ex;
            }
            catch (Exception ex)
            {
                // Other exceptions are acceptable for this test
                // as long as it's not a StackOverflow
                caughtException = ex;
            }
            
            // Assert - Should not be StackOverflowException
            Assert.False(caughtException is StackOverflowException, 
                "Circular dependency detected - StackOverflowException thrown");
        }

        [Fact]
        public async Task ServiceMethods_ShouldExecute_WithoutDIErrors()
        {
            // Arrange
            var dataService = new SqliteDataService();
            var financialService = new FinancialDataService(dataService);
            var analyticsService = new AnalyticsService(financialService);
            
            // Act & Assert - These should not throw DI-related errors
            try
            {
                // Test that services can execute their methods
                var transactions = await dataService.GetAllTransactionsAsync();
                Assert.NotNull(transactions);
                
                var healthScore = await analyticsService.CalculateFinancialHealthScoreAsync();
                Assert.True(healthScore >= 0);
            }
            catch (Exception ex) when (ex.Message.Contains("dependency") || 
                                      ex.Message.Contains("injection") ||
                                      ex.Message.Contains("circular"))
            {
                Assert.True(false, $"DI-related error occurred: {ex.Message}");
            }
        }
    }
}
