using Xunit;
using Moq;
using FluentAssertions;
using FinanzasPersonal.ViewModels;
using FinanzasPersonal.Services;
using FinanzasPersonal.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace FinanzasPersonal.Tests
{
    /// <summary>
    /// Pruebas unitarias para DashboardViewModel.
    /// Cobertura >90% en lógica de cálculo y validación de concurrencia.
    /// </summary>
    public class DashboardViewModelTests
    {
        private readonly Mock<ITransactionService> _mockTransactionService;
        private readonly Mock<IAssetLiabilityService> _mockAssetLiabilityService;

        public DashboardViewModelTests()
        {
            _mockTransactionService = new Mock<ITransactionService>();
            _mockAssetLiabilityService = new Mock<IAssetLiabilityService>();
        }

        private DashboardViewModel CreateViewModel()
        {
            return new DashboardViewModel(_mockTransactionService.Object, _mockAssetLiabilityService.Object);
        }

        [Fact]
        [Trait("Category", "Unit")]
        public async Task LoadDataAsync_CalculatesCashFlowCorrectly_IgnoringTransfers()
        {
            // Arrange (5.1)
            var transactions = new List<Transaction>
            {
                new Transaction { Type = TransactionType.Ingreso, Amount = 2500.50m, Date = DateTime.Now },
                new Transaction { Type = TransactionType.Gasto, Amount = 800.25m, Date = DateTime.Now },
                new Transaction { Type = TransactionType.Gasto, Amount = 200.00m, Date = DateTime.Now },
                new Transaction { Type = TransactionType.Transferencia, Amount = 1000m, Date = DateTime.Now } // Debe ser ignorada
            };
            _mockTransactionService.Setup(s => s.GetTransactionsForPeriodAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(transactions);
            var viewModel = CreateViewModel();

            // Act
            await viewModel.LoadDataAsync();

            // Assert
            // Cash Flow = Ingresos - Gastos = 2500.50 - (800.25 + 200.00) = 1500.25
            viewModel.CashFlow.Should().Be(1500.25m);
        }

        [Fact]
        [Trait("Category", "Unit")]
        public async Task LoadDataAsync_CalculatesDebtToAssetRatioCorrectly()
        {
            // Arrange (5.1)
            _mockAssetLiabilityService.Setup(s => s.GetTotalAssetsAsync()).ReturnsAsync(200000m);
            _mockAssetLiabilityService.Setup(s => s.GetTotalLiabilitiesAsync()).ReturnsAsync(50000m);
            var viewModel = CreateViewModel();

            // Act
            await viewModel.LoadDataAsync();

            // Assert
            // Ratio = Pasivos / Activos = 50000 / 200000 = 0.25
            viewModel.DebtToAssetRatio.Should().Be(0.25m);
        }

        [Fact]
        [Trait("Category", "Unit")]
        public async Task LoadDataAsync_CalculatesDataHealthScoreCorrectly()
        {
            // Arrange (5.1)
            var transactions = new List<Transaction>
            {
                new Transaction { Category = "Salario", IsCategorized = true },
                new Transaction { Category = "Supermercado", IsCategorized = true },
                new Transaction { Category = "Restaurante", IsCategorized = true },
                new Transaction { Category = "Sin Categoría", IsCategorized = false } // 1 de 4 sin categorizar
            };
            _mockTransactionService.Setup(s => s.GetTransactionsForPeriodAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(transactions);
            var viewModel = CreateViewModel();

            // Act
            await viewModel.LoadDataAsync();

            // Assert
            // Health Score = (Transacciones Categorizadas / Total Transacciones) * 100 = (3 / 4) * 100 = 75.0
            viewModel.DataHealthScore.Should().Be(75.0);
        }

        [Fact]
        [Trait("Category", "Concurrency")]
        public async Task ViewModel_Instances_DoNotShareMutableState_WhenRunInParallel()
        {
            // Arrange (5.3)
            var vm1 = CreateViewModel();
            var vm2 = CreateViewModel();

            // Simular diferentes datos para cada instancia
            _mockTransactionService.SetupSequence(s => s.GetTransactionsForPeriodAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .ReturnsAsync(new List<Transaction> { new Transaction { Type = TransactionType.Ingreso, Amount = 1000m } })
                .ReturnsAsync(new List<Transaction> { new Transaction { Type = TransactionType.Ingreso, Amount = 5000m } });

            // Act
            await Task.WhenAll(vm1.LoadDataAsync(), vm2.LoadDataAsync());

            // Assert
            vm1.CashFlow.Should().Be(1000m);
            vm2.CashFlow.Should().Be(5000m);
            vm1.CashFlow.Should().NotBe(vm2.CashFlow);
        }
    }
}