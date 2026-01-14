using FinanzasPersonal.Models;
using FinanzasPersonal.Services;
using FluentAssertions;
using Xunit;

namespace FinanzasPersonal.Tests.Services
{
    public class SqliteDataServiceTests : IDisposable
    {
        private readonly string _tempDbPath;
        private readonly SqliteDataService _service;

        public SqliteDataServiceTests()
        {
            _tempDbPath = Path.GetTempFileName();
            _service = new SqliteDataService(_tempDbPath);
        }

        [Fact]
        public async Task AddTransaction_ShouldPersistData()
        {
            // Arrange
            var transaction = new Transaction
            {
                Amount = 150.00m,
                Description = "Test Transaction",
                Category = "Test",
                Date = DateTime.Now,
                IsIncome = false
            };

            // Act
            await _service.AddTransactionAsync(transaction);
            var allTransactions = await _service.GetAllTransactionsAsync();

            // Assert
            allTransactions.Should().HaveCount(1);
            var saved = allTransactions.First();
            saved.Description.Should().Be("Test Transaction");
            saved.Amount.Should().Be(150.00m);
        }

        public void Dispose()
        {
            if (File.Exists(_tempDbPath))
            {
                try { File.Delete(_tempDbPath); } catch { }
            }
        }
    }
}