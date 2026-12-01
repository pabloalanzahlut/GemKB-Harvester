using System;
using Models = FinanzasPersonal.Models;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using System.Globalization;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using Microsoft.Extensions.Logging;

namespace FinanzasPersonal.Services
{
    public interface IExcelService
    {
        Task<IEnumerable<Models.Transaction>> ImportTransactionsAsync(string filePath);
        Task ExportTransactionsAsync(string filePath, IEnumerable<Models.Transaction> transactions);
        Task GenerateTemplateAsync(string filePath);
    }

    public class ExcelService : IExcelService, IDisposable
    {
        private readonly ILogger<ExcelService> _logger;
        private bool _disposed;

        public ExcelService(ILogger<ExcelService>? logger = null)
        {
            _logger = logger ?? new LoggerFactory().CreateLogger<ExcelService>();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public Task<IEnumerable<Models.Transaction>> ImportTransactionsAsync(string filePath)
        {
            try
            {
                _logger.LogInformation("Iniciando importación de Excel: {FilePath}", filePath);

                if (!File.Exists(filePath))
                {
                    _logger.LogWarning("Archivo no encontrado: {FilePath}", filePath);
                    return Task.FromResult<IEnumerable<Models.Transaction>>(new List<Models.Transaction>());
                }

                var transactions = new List<Models.Transaction>();
                var fileInfo = new FileInfo(filePath);

                using var package = new ExcelPackage(fileInfo);
                var workbook = package.Workbook;

                if (workbook.Worksheets["Gastos"] is ExcelWorksheet gastosSheet)
                    ProcessSheet(gastosSheet, transactions, isIncome: false);

                if (workbook.Worksheets["Ingresos"] is ExcelWorksheet ingresosSheet)
                    ProcessSheet(ingresosSheet, transactions, isIncome: true);

                _logger.LogInformation("Importación completada. Total: {Count}", transactions.Count);
                return Task.FromResult<IEnumerable<Models.Transaction>>(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importando Excel");
                return Task.FromResult<IEnumerable<Models.Transaction>>(new List<Models.Transaction>());
            }
        }

        public Task ExportTransactionsAsync(string filePath, IEnumerable<Models.Transaction> transactions)
        {
            try
            {
                _logger.LogInformation("Exportando a Excel: {FilePath}", filePath);

                var txList = transactions.ToList();
                var file = new FileInfo(filePath);
                if (file.Exists) file.Delete();

                using var package = new ExcelPackage(file);
                var worksheet = package.Workbook.Worksheets.Add("Transacciones");

                worksheet.Column(1).Width = 12;
                worksheet.Column(2).Width = 40;
                worksheet.Column(3).Width = 15;
                worksheet.Column(4).Width = 20;
                worksheet.Column(5).Width = 12;

                var headers = new[] { "Fecha", "Descripción", "Monto", "Categoría", "Es Ingreso" };
                for (int i = 0; i < headers.Length; i++)
                    worksheet.Cells[1, i + 1].Value = headers[i];

                using var headerRange = worksheet.Cells[1, 1, 1, headers.Length];
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(99, 102, 241));
                headerRange.Style.Font.Color.SetColor(Color.White);

                int row = 2;
                foreach (var tx in txList)
                {
                    worksheet.Cells[row, 1].Value = tx.Date.ToString("dd/MM/yyyy");
                    worksheet.Cells[row, 2].Value = tx.Description;
                    worksheet.Cells[row, 3].Value = tx.Amount;
                    worksheet.Cells[row, 4].Value = tx.Category;
                    worksheet.Cells[row, 5].Value = tx.IsIncome ? "SI" : "NO";
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                package.Save();
                _logger.LogInformation("Exportación completada");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exportando Excel");
                throw;
            }
        }

        public Task GenerateTemplateAsync(string filePath)
        {
            try
            {
                _logger.LogInformation("Generando plantilla: {FilePath}", filePath);

                var file = new FileInfo(filePath);
                if (file.Exists) file.Delete();

                using var package = new ExcelPackage(file);
                var worksheet = package.Workbook.Worksheets.Add("Plantilla");

                var headers = new[] { "Fecha (dd/mm/yyyy)", "Descripción", "Monto", "Categoría", "Es Ingreso (SI/NO)" };
                for (int i = 0; i < headers.Length; i++)
                    worksheet.Cells[1, i + 1].Value = headers[i];

                worksheet.Cells[2, 1].Value = DateTime.Now.ToString("dd/MM/yyyy");
                worksheet.Cells[2, 2].Value = "Ej: Supermercado";
                worksheet.Cells[2, 3].Value = 75.50;
                worksheet.Cells[2, 4].Value = "Alimentación";
                worksheet.Cells[2, 5].Value = "NO";

                var validation = worksheet.DataValidations.AddListValidation("E2:E1000");
                validation.Formula.Values.Add("SI");
                validation.Formula.Values.Add("NO");

                worksheet.Cells.AutoFitColumns();
                package.Save();
                _logger.LogInformation("Plantilla generada");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generando plantilla");
                throw;
            }
        }

        private void ProcessSheet(ExcelWorksheet sheet, List<Models.Transaction> transactions, bool isIncome)
        {
            var startRow = 5;
            var categoryColumn = 2;
            var year = DateTime.Now.Year;

            if (sheet.Dimension == null) return;

            for (int row = startRow; row <= sheet.Dimension.End.Row; row++)
            {
                var category = sheet.Cells[row, categoryColumn].Text.Trim();
                if (string.IsNullOrWhiteSpace(category)) continue;

                for (int col = 3; col <= 14; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    if (string.IsNullOrWhiteSpace(cellValue) ||
                        !decimal.TryParse(cellValue.Replace("[$ €]", "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var amount))
                        continue;

                    if (amount == 0) continue;

                    var monthIndex = col - 2;
                    var date = new DateTime(year, monthIndex, 1);

                    transactions.Add(new Models.Transaction
                    {
                        Date = date,
                        Description = $"{(isIncome ? "Ingreso" : "Gasto")} en {category}",
                        Category = category,
                        Amount = Math.Abs(amount),
                        IsIncome = isIncome
                    });
                }
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
            }
        }
    }
}
