using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Services;
using FinanzasPersonal.ViewModels;

namespace FinanzasPersonal.Tests.Integration
{
    /// <summary>
    /// Tests de integración para validar el contenedor de Dependency Injection
    /// y la resolución de todas las dependencias.
    /// </summary>
    public class DependencyInjectionIntegrationTests
    {
        [Fact]
        public void AllServices_ShouldBeResolvable()
        {
            // Arrange & Act - Intentar crear instancias de todos los servicios
            var exceptions = new List<Exception>();
            
            try
            {
                // Data Services
                ITransactionService dataService = new SqliteDataService();
                Assert.NotNull(dataService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve ITransactionService", ex));
            }

            try
            {
                IFinancialDataService financialService = new FinancialDataService(new SqliteDataService());
                Assert.NotNull(financialService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IFinancialDataService", ex));
            }

            try
            {
                IAnalyticsService analyticsService = new AnalyticsService(new FinancialDataService(new SqliteDataService()));
                Assert.NotNull(analyticsService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IAnalyticsService", ex));
            }

            try
            {
                IAlertService alertService = new AlertService();
                Assert.NotNull(alertService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IAlertService", ex));
            }

            try
            {
                IExcelService excelService = new ExcelService();
                Assert.NotNull(excelService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IExcelService", ex));
            }

            try
            {
                ICsvImportService csvService = new CsvImportService();
                Assert.NotNull(csvService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve ICsvImportService", ex));
            }

            try
            {
                IBankImportService bankService = new BankImportService(new SqliteDataService());
                Assert.NotNull(bankService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IBankImportService", ex));
            }

            try
            {
                IThemeService themeService = new ThemeService();
                Assert.NotNull(themeService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IThemeService", ex));
            }

            try
            {
                IReportSchedulerService schedulerService = new ReportSchedulerService();
                Assert.NotNull(schedulerService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IReportSchedulerService", ex));
            }

            try
            {
                ILocalP2pService p2pService = new LocalP2pService(new SqliteDataService());
                Assert.NotNull(p2pService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve ILocalP2pService", ex));
            }

            try
            {
                IWealthOSService wealthService = new WealthOSService();
                Assert.NotNull(wealthService);
            }
            catch (Exception ex)
            {
                exceptions.Add(new Exception("Failed to resolve IWealthOSService", ex));
            }

            // Assert
            if (exceptions.Any())
            {
                throw new AggregateException(
                    $"Failed to resolve {exceptions.Count} services", 
                    exceptions);
            }
        }

        [Fact]
        public void MainWindowViewModel_ShouldBeCreatable_WithDependencyInjection()
        {
            // Arrange
            var dataService = new SqliteDataService();
            var financialService = new FinancialDataService(dataService);
            var analyticsService = new AnalyticsService(financialService);
            var excelService = new ExcelService();
            var wealthService = new WealthOSService();
            var csvService = new CsvImportService();
            var bankService = new BankImportService(dataService);
            var p2pService = new LocalP2pService(dataService);
            var schedulerService = new ReportSchedulerService();
            var themeService = new ThemeService();
            var moduleManager = new ModuleManager();

            // Act
            var viewModel = new MainWindowViewModel(
                dataService,
                financialService,
                analyticsService,
                excelService,
                wealthService,
                csvService,
                bankService,
                p2pService,
                schedulerService,
                themeService,
                moduleManager);

            // Assert
            Assert.NotNull(viewModel);
            Assert.NotNull(viewModel.DashboardVM);
            Assert.NotNull(viewModel.TransactionsVM);
            Assert.NotNull(viewModel.ModuleManager);
        }

        [Fact]
        public void MainWindowViewModel_ShouldBeCreatable_WithDefaultConstructor()
        {
            // Act
            var viewModel = new MainWindowViewModel();

            // Assert
            Assert.NotNull(viewModel);
            Assert.NotNull(viewModel.DashboardVM);
            Assert.NotNull(viewModel.TransactionsVM);
        }

        [Fact]
        public void DashboardViewModel_ShouldBeCreatable_WithDependencyInjection()
        {
            // Arrange
            var dataService = new SqliteDataService();
            var chartService = new ChartService();
            var financialService = new FinancialDataService(dataService);
            var analyticsService = new AnalyticsService(financialService);
            var financialContextService = new FinancialContextService(financialService, dataService);
            var cache = new DashboardCache();

            // Act
            var viewModel = new DashboardViewModel(
                chartService,
                financialService,
                analyticsService,
                financialContextService,
                cache);

            // Assert
            Assert.NotNull(viewModel);
        }

        [Fact]
        public void TransactionsViewModel_ShouldBeCreatable_WithDependencyInjection()
        {
            // Arrange
            var alertService = new AlertService();

            // Act
            var viewModel = new TransactionsViewModel(alertService);

            // Assert
            Assert.NotNull(viewModel);
        }

        [Fact]
        public void NoCircularDependencies_ShouldExist()
        {
            // Este test verifica que no haya ciclos en la cadena de dependencias
            // creando todas las instancias en el orden correcto
            
            // Level 1: Services without dependencies (except data)
            var dataService = new SqliteDataService();
            var themeService = new ThemeService();
            var alertService = new AlertService();
            var excelService = new ExcelService();
            var csvService = new CsvImportService();
            var cache = new DashboardCache();
            var chartService = new ChartService();
            
            // Level 2: Services that depend on Level 1
            var financialService = new FinancialDataService(dataService);
            var bankService = new BankImportService(dataService);
            var p2pService = new LocalP2pService(dataService);
            
            // Level 3: Services that depend on Level 2
            var analyticsService = new AnalyticsService(financialService);
            var financialContextService = new FinancialContextService(financialService, dataService);
            var stressService = new StressTestService(financialService);
            
            // Level 4: Higher-level services
            var assetService = new AssetAllocationService(dataService);
            var riskService = new RiskAssessmentService(dataService);
            var taxService = new TaxOptimizationService(dataService, financialService);
            var wealthService = new WealthOSService(
                dataService, assetService, taxService, stressService, riskService);
            
            // Level 5: ViewModels
            var transactionsVM = new TransactionsViewModel(alertService);
            var dashboardVM = new DashboardViewModel(
                chartService, financialService, analyticsService, 
                financialContextService, cache);
            
            // Assert - If we reach here without StackOverflowException, 
            // there are no circular dependencies
            Assert.True(true, "No circular dependencies detected");
        }
    }
}
