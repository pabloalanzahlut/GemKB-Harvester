using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Models;
using System.Globalization;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace FinanzasPersonal.Services
{
    public class ExcelService : IExcelService
    {
        public ExcelService()
        {
            // Configurar contexto de licencia para EPPlus (Comunidad/No Comercial)
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public async Task<IEnumerable<Transaction>> ImportTransactionsAsync(string filePath)
        {
            var transactions = new List<Transaction>();
            var fileInfo = new FileInfo(filePath);

            if (!fileInfo.Exists) 
                throw new FileNotFoundException("El archivo no existe.", filePath);

            using (var package = new ExcelPackage(fileInfo))
            {
                var workbook = package.Workbook;

                // Process "Gastos" sheet
                if (workbook.Worksheets["Gastos"] is ExcelWorksheet gastosSheet)
                {
                    ProcessAnnualBudgetSheet(gastosSheet, transactions, isIncome: false);
                }

                // Process "Ingresos" sheet
                if (workbook.Worksheets["Ingresos"] is ExcelWorksheet ingresosSheet)
                {
                    ProcessAnnualBudgetSheet(ingresosSheet, transactions, isIncome: true);
                }
            }

            return await Task.FromResult(transactions);
        }

        private void ProcessAnnualBudgetSheet(ExcelWorksheet sheet, List<Transaction> transactions, bool isIncome)
        {
            var startRow = 5; // As per your file structure
            var categoryColumn = 2; // Column B

            // Detectar año desde el encabezado (fila 3, columna C en adelante)
            var year = DateTime.Now.Year;
            if (sheet.Dimension?.End.Row >= 3 && sheet.Cells[3, 3].Value is string header)
            {
                // Extraer año de "Jan 2025", "Ene 2025", etc.
                var parts = header.Split(' ');
                if (parts.Length > 1 && int.TryParse(parts[^1], out var detectedYear))
                    year = detectedYear;
            }

            if (sheet.Dimension == null) return;

            for (int row = startRow; row <= sheet.Dimension.End.Row; row++)
            {
                var category = sheet.Cells[row, categoryColumn].Text.Trim();
                if (string.IsNullOrWhiteSpace(category)) continue;

                // Columns C to N (Jan to Dec)
                for (int col = 3; col <= 14; col++)
                {
                    var cellValue = sheet.Cells[row, col].Value?.ToString();
                    
                    // Skip if cell is empty or not a valid number
                    if (string.IsNullOrWhiteSpace(cellValue) || !decimal.TryParse(cellValue.Replace("[$ €]", "").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var amount))
                        continue;

                    if (amount == 0) continue;

                    // Determine the date based on the column
                    var monthIndex = col - 2; // C=3 -> month 1 (Jan)
                    var date = new DateTime(year, monthIndex, 1);

                    transactions.Add(new Transaction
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

        public async Task ExportTransactionsAsync(string filePath, IEnumerable<Transaction> transactions)
        {
            var file = new FileInfo(filePath);
            if (file.Exists) file.Delete();

            using (var package = new ExcelPackage(file))
            {
                var worksheet = package.Workbook.Worksheets.Add("Transacciones");

                // Cabeceras
                var headers = new[] { "Fecha", "Descripción", "Monto", "Categoría", "Es Ingreso" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                }

                // Estilo para cabecera
                using (var range = worksheet.Cells[1, 1, 1, headers.Length])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(63, 63, 70));
                    range.Style.Font.Color.SetColor(Color.White);
                }

                int row = 2;
                foreach (var tx in transactions)
                {
                    worksheet.Cells[row, 1].Value = tx.Date.ToString("dd/MM/yyyy");
                    worksheet.Cells[row, 2].Value = tx.Description;
                    worksheet.Cells[row, 3].Value = tx.Amount;
                    worksheet.Cells[row, 4].Value = tx.Category;
                    worksheet.Cells[row, 5].Value = tx.IsIncome ? "SI" : "NO";
                    
                    // Formato condicional simple
                    if (tx.IsIncome)
                        worksheet.Cells[row, 3].Style.Font.Color.SetColor(Color.Green);
                    
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                await package.SaveAsync();
            }
        }

        public async Task GenerateTemplateAsync(string filePath)
        {
            var file = new FileInfo(filePath);
            if (file.Exists) file.Delete();

            using (var package = new ExcelPackage(file))
            {
                var worksheet = package.Workbook.Worksheets.Add("Plantilla");

                // Cabeceras
                worksheet.Cells[1, 1].Value = "Fecha (dd/mm/yyyy)";
                worksheet.Cells[1, 2].Value = "Descripción";
                worksheet.Cells[1, 3].Value = "Monto";
                worksheet.Cells[1, 4].Value = "Categoría";
                worksheet.Cells[1, 5].Value = "Es Ingreso (SI/NO)";

                // Estilo
                using (var range = worksheet.Cells[1, 1, 1, 5])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(Color.LightBlue);
                }

                // Datos de ejemplo
                worksheet.Cells[2, 1].Value = DateTime.Now.ToString("dd/MM/yyyy");
                worksheet.Cells[2, 2].Value = "Ej: Supermercado";
                worksheet.Cells[2, 3].Value = 50.00;
                worksheet.Cells[2, 4].Value = "Alimentación";
                worksheet.Cells[2, 5].Value = "NO";

                worksheet.Cells[3, 1].Value = DateTime.Now.ToString("dd/MM/yyyy");
                worksheet.Cells[3, 2].Value = "Ej: Nómina";
                worksheet.Cells[3, 3].Value = 2500.00;
                worksheet.Cells[3, 4].Value = "Ingresos";
                worksheet.Cells[3, 5].Value = "SI";

                worksheet.Cells.AutoFitColumns();

                // Validación de datos para columna "Es Ingreso"
                var validation = worksheet.DataValidations.AddListValidation("E2:E1000");
                validation.Formula.Values.Add("SI");
                validation.Formula.Values.Add("NO");
                validation.ShowErrorMessage = true;
                validation.Error = "Seleccione SI o NO de la lista.";

                await package.SaveAsync();
            }
        }

        public async Task<string> ExtractFinancialContextAsync(string filePath)
        {
            if (!File.Exists(filePath)) return string.Empty;

            var contextData = new Dictionary<string, object>();
            contextData["extraction_date"] = DateTime.Now.ToString("yyyy-MM-dd");
            contextData["source_file"] = Path.GetFileName(filePath);

            using (var package = new ExcelPackage(new FileInfo(filePath)))
            {
                foreach (var sheet in package.Workbook.Worksheets)
                {
                    if (sheet.Dimension == null) continue;

                    var sheetData = new List<Dictionary<string, object>>();
                    var headers = new List<string>();

                    // Leer cabeceras (Fila 1)
                    for (int col = 1; col <= sheet.Dimension.Columns; col++)
                    {
                        headers.Add(sheet.Cells[1, col].Text.Trim());
                    }

                    // Leer datos (Filas 2+)
                    for (int row = 2; row <= Math.Min(sheet.Dimension.Rows, 5000); row++) // Límite aumentado para presupuestos anuales
                    {
                        var rowData = new Dictionary<string, object>();
                        for (int col = 1; col <= headers.Count; col++)
                        {
                            var cellValue = sheet.Cells[row, col].Text;
                            if (!string.IsNullOrWhiteSpace(cellValue))
                            {
                                rowData[headers[col - 1]] = cellValue;
                            }
                        }
                        if (rowData.Count > 0) sheetData.Add(rowData);
                    }
                    contextData[sheet.Name] = sheetData;
                }
            }

            return JsonSerializer.Serialize(contextData, new JsonSerializerOptions { WriteIndented = true });
        }

        public Task<BusinessContext> ExtractBusinessContextAsync(string filePath)
        {
            return Task.FromResult(new BusinessContext
            { 
                BusinessTypes = new List<EvaluatedBusinessModel> 
                { 
                    new EvaluatedBusinessModel { Category = "General", Type = "Consultoría/E-commerce", Description = "Simulado" } 
                },
                Content = "Contexto simulado" 
            });
        }
    }
}