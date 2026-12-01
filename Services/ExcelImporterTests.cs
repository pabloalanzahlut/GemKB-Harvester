namespace FinanzasPersonal.Tests
{
    [TestClass]
    public class ExcelImporterTests
    {
        private ExcelImporter _importer;

        [TestInitialize]
        public void Setup()
        {
            _importer = new ExcelImporter();
        }

        [TestMethod]
        public async Task ImportFromCsvAsync_ValidSpanishCulture()
        {
            var tempFile = Path.GetTempFileName();
            await File.WriteAllTextAsync(tempFile, "Date,Description,Category,Amount,Type\n2024-01-15,Test,Test,100.50,Ingreso");

            var result = await _importer.ImportFromCsvAsync(tempFile);

            File.Delete(tempFile);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.ValidRows);
        }

        [TestMethod]
        public async Task ImportFromCsvAsync_EmptyFile()
        {
            var tempFile = Path.GetTempFileName();
            await File.WriteAllTextAsync(tempFile, "Date,Description,Category,Amount,Type");

            var result = await _importer.ImportFromCsvAsync(tempFile);

            File.Delete(tempFile);

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(0, result.ValidRows);
        }
    }
}