using Xunit;
using Moq;
using FinanzasPersonal.Services;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace FinanzasPersonal.Tests.Services
{
    public class AnalyticsServiceTests
    {
        private readonly Mock<IFinancialDataService> _mockDataService;
        private readonly AnalyticsService _service;

        public AnalyticsServiceTests()
        {
            _mockDataService = new Mock<IFinancialDataService>();
            _service = new AnalyticsService(_mockDataService.Object);
        }

        [Fact]
        public async Task CalculateSavingsRate_ReturnsCorrectPercentage()
        {
            // Arrange
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 1000 }, // Ingreso
                new Transaction { Amount = -200 }, // Gasto
                new Transaction { Amount = -300 }  // Gasto
            };
            // Ingreso Total: 1000, Gastos: 500. Ahorro: 500. Tasa: 50%

            _mockDataService.Setup(s => s.GetAllTransactionsAsync())
                .ReturnsAsync(transactions);

            // Act
            var result = await _service.CalculateSavingsRateAsync();

            // Assert
            Assert.Equal(50m, result);
        }

        [Fact]
        public async Task CalculateFinancialHealthScore_ReturnsMaxScore_ForHighSavings()
        {
            // Arrange
            var transactions = new List<Transaction>
            {
                new Transaction { Amount = 1000 },
                new Transaction { Amount = -100 } // 90% Ahorro
            };

            _mockDataService.Setup(s => s.GetAllTransactionsAsync())
                .ReturnsAsync(transactions);

            // Act
            var score = await _service.CalculateFinancialHealthScoreAsync();

            // Assert
            // >50% ahorro suma 100 puntos según la lógica actual
            Assert.Equal(100, score);
        }
    }
}