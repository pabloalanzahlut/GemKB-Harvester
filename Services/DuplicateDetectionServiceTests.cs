namespace FinanzasPersonal.Tests
{
    [TestClass]
    public class DuplicateDetectionServiceTests
    {
        private DuplicateDetectionService _duplicateService;

        [TestInitialize]
        public void Setup()
        {
            _duplicateService = new DuplicateDetectionService();
        }

        [TestMethod]
        public void CalculateTransactionHash_ConsistentHash()
        {
            var transaction = new Transaction
            {
                Date = new DateTime(2024, 1, 15),
                Amount = 100.50m,
                Description = "Test",
                Category = "Test"
            };

            var hash1 = _duplicateService.CalculateTransactionHash(transaction);
            var hash2 = _duplicateService.CalculateTransactionHash(transaction);

            Assert.AreEqual(hash1, hash2);
        }

        [TestMethod]
        public void CalculateTransactionHash_DifferentTransactions()
        {
            var transaction1 = new Transaction
            {
                Date = new DateTime(2024, 1, 15),
                Amount = 100.50m,
                Description = "Test1",
                Category = "Test"
            };

            var transaction2 = new Transaction
            {
                Date = new DateTime(2024, 1, 15),
                Amount = 100.50m,
                Description = "Test2",
                Category = "Test"
            };

            var hash1 = _duplicateService.CalculateTransactionHash(transaction1);
            var hash2 = _duplicateService.CalculateTransactionHash(transaction2);

            Assert.AreNotEqual(hash1, hash2);
        }

        [TestMethod]
        public void DetectDuplicates_FindsDuplicates()
        {
            var existingTransactions = new List<Transaction>
            {
                new() { Date = new DateTime(2024, 1, 15), Amount = 100, Description = "Test", Category = "Test" }
            };

            var newTransactions = new List<Transaction>
            {
                new() { Date = new DateTime(2024, 1, 15), Amount = 100, Description = "Test", Category = "Test" },
                new() { Date = new DateTime(2024, 1, 16), Amount = 200, Description = "New", Category = "Test" }
            };

            var result = _duplicateService.DetectDuplicates(newTransactions, existingTransactions);

            Assert.AreEqual(1, result.UniqueCount);
            Assert.AreEqual(1, result.DuplicateCount);
        }
    }
}