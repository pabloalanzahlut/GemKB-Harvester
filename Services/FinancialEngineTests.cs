namespace FinanzasPersonal.Tests
{
    [TestClass]
    public class FinancialEngineTests
    {
        private FinancialEngine _financialEngine;

        [TestInitialize]
        public void Setup()
        {
            _financialEngine = new FinancialEngine();
        }

        [TestMethod]
        public void CalculateNetCashFlow_ExcludesTransfers()
        {
            var transactions = new List<Transaction>
            {
                new() { Date = DateTime.Now, Amount = 1000, IsIncome = true, IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 500, IsIncome = false, IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 200, IsIncome = false, IsTransfer = true }
            };

            var result = _financialEngine.CalculateNetCashFlow(transactions);

            Assert.AreEqual(500m, result);
        }

        [TestMethod]
        public void CalculateSavingsRate_ValidInput()
        {
            var transactions = new List<Transaction>
            {
                new() { Date = DateTime.Now, Amount = 2000, IsIncome = true, IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 800, IsIncome = false, IsTransfer = false }
            };

            var result = _financialEngine.CalculateSavingsRate(transactions, 2000);

            Assert.AreEqual(60m, result);
        }

        [TestMethod]
        public void CalculateTotalIncome_ExcludesTransfers()
        {
            var transactions = new List<Transaction>
            {
                new() { Date = DateTime.Now, Amount = 1000, IsIncome = true, IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 500, IsIncome = true, IsTransfer = true }
            };

            var result = _financialEngine.CalculateTotalIncome(transactions);

            Assert.AreEqual(1000m, result);
        }

        [TestMethod]
        public void CalculateExpensesByCategory_Grouping()
        {
            var transactions = new List<Transaction>
            {
                new() { Date = DateTime.Now, Amount = 100, IsIncome = false, Category = "Comida", IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 200, IsIncome = false, Category = "Comida", IsTransfer = false },
                new() { Date = DateTime.Now, Amount = 150, IsIncome = false, Category = "Transporte", IsTransfer = false }
            };

            var result = _financialEngine.CalculateExpensesByCategory(transactions);

            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(300m, result["Comida"]);
            Assert.AreEqual(150m, result["Transporte"]);
        }
    }
}