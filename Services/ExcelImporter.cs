using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using OfficeOpenXml;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class ExcelImporter : IExcelImporter
    {
        private readonly CultureInfo[] _supportedCultures = new[]
        {
            new CultureInfo("es-ES"),
            new CultureInfo("es-MX"),
            new CultureInfo("de-DE"),
            new CultureInfo("fr-FR"),
            new CultureInfo("it-IT"),
            new CultureInfo("pt-PT"),
            new CultureInfo("en-US")
        };

        public async Task<ImportResult> ImportFromCsvAsync(string filePath)
        {
            var result = new ImportResult();
            result.ImportedTransactions = new List<Transaction>();

            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                {
                    result.ErrorMessage = $"El archivo no existe: {filePath}";
                    result.IsSuccess = false;
                    return result;
                }

                var lines = await File.ReadAllLinesAsync(filePath);
                if (lines.Length <= 1)
                {
                    result.ErrorMessage = "El archivo está vacío o solo contiene cabecera.";
                    result.IsSuccess = false;
                    return result;
                }

                var culture = DetectCultureFromFile(filePath);
                result.CultureUsed = culture.Name;

                for (int i = 1; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var transaction = ParseCsvLine(line, culture);
                        if (transaction != null)
                        {
                            transaction.SourceFile = filePath;
                            result.ImportedTransactions.Add(transaction);
                            result.ValidRows++;
                        }
                        else
                        {
                            result.InvalidRows++;
                            result.ErrorDetails.Add($"Fila {i + 1}: No se pudo parsear.");
                        }
                    }
                    catch (Exception ex)
                    {
                        result.InvalidRows++;
                        result.ErrorDetails.Add($"Fila {i + 1}: {ex.Message}");
                    }
                }

                result.IsSuccess = true;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error crítico al importar: {ex.Message}";
            }

            return result;
        }

        public async Task<ImportResult> ImportFromExcelAsync(string filePath)
        {
            var result = new ImportResult();
            result.ImportedTransactions = new List<Transaction>();

            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                {
                    result.ErrorMessage = $"El archivo no existe: {filePath}";
                    result.IsSuccess = false;
                    return result;
                }

                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                if (extension == ".csv")
                {
                    return await ImportFromCsvAsync(filePath);
                }

                if (extension == ".xlsx" || extension == ".xls")
                {
                    return await ImportFromExcelRealAsync(filePath);
                }

                result.ErrorMessage = $"Formato no soportado: {extension}";
                result.IsSuccess = false;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error crítico al importar Excel: {ex.Message}";
            }

            return result;
        }

        private async Task<ImportResult> ImportFromExcelRealAsync(string filePath)
        {
            var result = new ImportResult();
            result.ImportedTransactions = new List<Transaction>();

            try
            {
                var culture = DetectCultureFromFile(filePath);
                result.CultureUsed = culture.Name;

                using var package = new ExcelPackage(new FileInfo(filePath));
                
                if (package.Workbook.Worksheets.Count == 0)
                {
                    result.ErrorMessage = "El archivo Excel no contiene hojas.";
                    result.IsSuccess = false;
                    return result;
                }

                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    var sheetResult = ParseExcelWorksheet(worksheet, culture, filePath);
                    result.ImportedTransactions.AddRange(sheetResult.Transactions);
                    result.ValidRows += sheetResult.ValidRows;
                    result.InvalidRows += sheetResult.InvalidRows;
                    result.SheetsProcessed++;
                }

                result.IsSuccess = true;
                result.Message = $"Importadas {result.ValidRows} transacciones de {result.SheetsProcessed} hojas.";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error crítico al importar Excel: {ex.Message}";
            }

            return result;
        }

        private SheetParseResult ParseExcelWorksheet(ExcelWorksheet worksheet, CultureInfo culture, string sourceFile)
        {
            var result = new SheetParseResult();

            try
            {
                var rowCount = worksheet.Dimension?.Rows ?? 0;
                var colCount = worksheet.Dimension?.Columns ?? 0;

                if (rowCount <= 1)
                {
                    result.ValidRows = 0;
                    result.InvalidRows = 0;
                    return result;
                }

                for (int row = 2; row <= rowCount; row++)
                {
                    try
                    {
                        var transaction = ParseExcelRow(worksheet, row, colCount, culture);
                        if (transaction != null)
                        {
                            transaction.SourceFile = sourceFile;
                            transaction.SourceSheet = worksheet.Name;
                            result.Transactions.Add(transaction);
                            result.ValidRows++;
                        }
                        else
                        {
                            result.InvalidRows++;
                        }
                    }
                    catch
                    {
                        result.InvalidRows++;
                    }
                }
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Error parseando hoja {worksheet.Name}: {ex.Message}";
            }

            return result;
        }

        private Transaction? ParseExcelRow(ExcelWorksheet worksheet, int row, int colCount, CultureInfo culture)
        {
            if (colCount < 4) return null;

            var dateStr = worksheet.Cells[row, 1].Value?.ToString() ?? "";
            var description = worksheet.Cells[row, 2].Value?.ToString() ?? "";
            var category = worksheet.Cells[row, 3].Value?.ToString() ?? "";
            var amountStr = worksheet.Cells[row, 4].Value?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(description) && string.IsNullOrWhiteSpace(amountStr))
                return null;

            if (!DateTime.TryParse(dateStr, culture, DateTimeStyles.None, out var date))
            {
                date = DateTime.Now;
            }

            amountStr = CleanAmountString(amountStr);
            if (!decimal.TryParse(amountStr, NumberStyles.Currency, culture, out var amount))
            {
                if (!decimal.TryParse(amountStr, out amount))
                {
                    return null;
                }
            }

            var isTransfer = category.Contains("Transferencia", StringComparison.OrdinalIgnoreCase) ||
                            category.Contains("Movimiento Interno", StringComparison.OrdinalIgnoreCase);

            var isIncome = !isTransfer && amount >= 0;
            if (colCount > 4)
            {
                var typeStr = worksheet.Cells[row, 5].Value?.ToString() ?? "";
                if (!string.IsNullOrWhiteSpace(typeStr))
                {
                    if (Enum.TryParse<TransactionType>(typeStr, out var parsedType))
                    {
                        isTransfer = parsedType == TransactionType.Transferencia;
                        isIncome = parsedType == TransactionType.Ingreso;
                    }
                }
            }

            return new Transaction
            {
                Date = date,
                Description = description.Trim(),
                Category = category.Trim(),
                Amount = Math.Abs(amount),
                IsIncome = isIncome,
                IsTransfer = isTransfer,
                SourceSheet = worksheet.Name,
                CreatedAt = DateTime.UtcNow
            };
        }

        public async Task<ImportResult> ImportFromAllSheetsAsync(string filePath)
        {
            return await ImportFromExcelRealAsync(filePath);
        }

        public async Task<ImportResult> ImportFromSpecificSheetAsync(string filePath, string sheetName)
        {
            var result = new ImportResult();
            result.ImportedTransactions = new List<Transaction>();

            try
            {
                if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                {
                    result.ErrorMessage = $"El archivo no existe: {filePath}";
                    result.IsSuccess = false;
                    return result;
                }

                var culture = DetectCultureFromFile(filePath);
                result.CultureUsed = culture.Name;

                using var package = new ExcelPackage(new FileInfo(filePath));
                var worksheet = package.Workbook.Worksheets[sheetName];

                if (worksheet == null)
                {
                    result.ErrorMessage = $"No se encontró la hoja: {sheetName}";
                    result.IsSuccess = false;
                    return result;
                }

                var sheetResult = ParseExcelWorksheet(worksheet, culture, filePath);
                result.ImportedTransactions = sheetResult.Transactions;
                result.ValidRows = sheetResult.ValidRows;
                result.InvalidRows = sheetResult.InvalidRows;
                result.IsSuccess = true;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error crítico al importar: {ex.Message}";
            }

            return result;
        }

        public List<string> GetExcelSheetNames(string filePath)
        {
            var sheetNames = new List<string>();

            try
            {
                if (!File.Exists(filePath)) return sheetNames;

                using var package = new ExcelPackage(new FileInfo(filePath));
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    sheetNames.Add(worksheet.Name);
                }
            }
            catch
            {
            }

            return sheetNames;
        }

        public async Task<ImportResult> ImportWithDeduplicationAsync(string filePath, List<Transaction> existingTransactions, IDuplicateDetectionService? duplicateService = null)
        {
            var result = new ImportResult();
            result.ImportedTransactions = new List<Transaction>();

            try
            {
                var importResult = await ImportFromExcelAsync(filePath);
                
                if (!importResult.IsSuccess)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = importResult.ErrorMessage;
                    return result;
                }

                duplicateService ??= new DuplicateDetectionService();
                var duplicateResult = duplicateService.DetectDuplicates(importResult.ImportedTransactions, existingTransactions);

                result.ImportedTransactions = duplicateResult.UniqueTransactions;
                result.ValidRows = importResult.ValidRows;
                result.InvalidRows = importResult.InvalidRows;
                result.CultureUsed = importResult.CultureUsed;
                result.IsSuccess = true;
                result.DuplicatesRemoved = duplicateResult.DuplicateCount;
                result.Message = $"Importadas {duplicateResult.UniqueCount} transacciones únicas. {duplicateResult.DuplicateCount} duplicados ignorados.";
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Error en importación con deduplicación: {ex.Message}";
            }

            return result;
        }

        private Transaction? ParseCsvLine(string line, CultureInfo culture)
        {
            var parts = line.Split(',');
            if (parts.Length < 4) return null;

            var dateStr = parts[0].Trim().Trim('"');
            if (!DateTime.TryParse(dateStr, culture, DateTimeStyles.None, out var date))
            {
                date = DateTime.Now;
            }

            var description = parts[1].Trim('"').Trim();
            var category = parts[2].Trim('"').Trim();
            var amountStr = parts[3].Trim('"').Trim();

            amountStr = CleanAmountString(amountStr);
            if (!decimal.TryParse(amountStr, NumberStyles.Currency, culture, out var amount))
            {
                if (!decimal.TryParse(amountStr, out amount))
                {
                    return null;
                }
            }

            var isTransfer = category.Contains("Transferencia", StringComparison.OrdinalIgnoreCase) ||
                            category.Contains("Movimiento Interno", StringComparison.OrdinalIgnoreCase);

            var isIncome = !isTransfer && amount >= 0;
            if (parts.Length > 4 && Enum.TryParse<TransactionType>(parts[4], out var parsedType))
            {
                isTransfer = parsedType == TransactionType.Transferencia;
                isIncome = parsedType == TransactionType.Ingreso;
            }

            return new Transaction
            {
                Date = date,
                Description = description,
                Category = category,
                Amount = Math.Abs(amount),
                IsIncome = isIncome,
                IsTransfer = isTransfer,
                CreatedAt = DateTime.UtcNow
            };
        }

        private string CleanAmountString(string amountStr)
        {
            amountStr = amountStr.Replace(" ", "");
            amountStr = amountStr.Replace("\t", "");

            if (System.Text.RegularExpressions.Regex.IsMatch(amountStr, @"^\d{1,3}(\.\d{3})*,\d+$"))
            {
                amountStr = amountStr.Replace(".", "");
                amountStr = amountStr.Replace(",", ".");
            }
            else if (System.Text.RegularExpressions.Regex.IsMatch(amountStr, @"^\d{1,3}(,\d{3})*\.\d+$"))
            {
                amountStr = amountStr.Replace(",", "");
            }

            var errorPatterns = new[] { "#NAME?", "#VALUE!", "#REF!", "#DIV/0!", "#NULL!", "#NUM!", "#N/A" };
            foreach (var pattern in errorPatterns)
            {
                if (amountStr.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    return "0";
                }
            }

            return amountStr;
        }

        private CultureInfo DetectCultureFromFile(string filePath)
        {
            try
            {
                var firstLines = File.ReadLines(filePath).Take(5).ToList();
                foreach (var culture in _supportedCultures)
                {
                    foreach (var line in firstLines)
                    {
                        var parts = line.Split(',');
                        if (parts.Length >= 4)
                        {
                            var amountStr = parts[3].Trim('"').Trim();
                            amountStr = CleanAmountString(amountStr);
                            if (decimal.TryParse(amountStr, NumberStyles.Currency, culture, out _))
                            {
                                return culture;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return new CultureInfo("es-ES");
        }
    }

    public class ImportResult
    {
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public string? Message { get; set; }
        public List<Transaction> ImportedTransactions { get; set; } = new();
        public int ValidRows { get; set; }
        public int InvalidRows { get; set; }
        public string CultureUsed { get; set; } = "es-ES";
        public List<string> ErrorDetails { get; set; } = new();
        public int SheetsProcessed { get; set; }
        public int DuplicatesRemoved { get; set; }
    }

    public class SheetParseResult
    {
        public List<Transaction> Transactions { get; set; } = new();
        public int ValidRows { get; set; }
        public int InvalidRows { get; set; }
        public string? ErrorMessage { get; set; }
    }
}