using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FinanzasPersonal.Models;
using iText.Kernel.Colors;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.IO.Image;
using LiveChartsCore.SkiaSharpView.SKCharts;
using SkiaSharp;
using FinanzasPersonal.Core.Services; // Para WealthOSMetrics si fuera necesario, usaremos FinancialContext

namespace FinanzasPersonal.Services
{
    public class PdfReportService
    {
        public void GenerateMonthlyReport(string filePath, FinancialSummary summary, List<Transaction> transactions)
        {
            using var writer = new PdfWriter(filePath);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);

            // Branding Colors
            var primaryColor = new DeviceRgb(99, 102, 241); // #6366f1
            var headerBg = new DeviceRgb(45, 45, 68);

            // 1. Header
            document.Add(new Paragraph("FINANZAS PERSONAL AI")
                .SetFontSize(24)
                .SetBold()
                .SetFontColor(primaryColor)
                .SetTextAlignment(TextAlignment.CENTER));

            document.Add(new Paragraph($"Reporte Financiero - {DateTime.Now:MMMM yyyy}")
                .SetFontSize(16)
                .SetTextAlignment(TextAlignment.CENTER));

            document.Add(new Paragraph("\n"));

            // 2. Resumen Ejecutivo
            document.Add(new Paragraph("Resumen Ejecutivo")
                .SetFontSize(14)
                .SetBold()
                .SetFontColor(primaryColor));

            var table = new Table(UnitValue.CreatePercentArray(4)).UseAllAvailableWidth();
            table.AddHeaderCell(CreateHeaderCell("Ingresos", headerBg));
            table.AddHeaderCell(CreateHeaderCell("Gastos", headerBg));
            table.AddHeaderCell(CreateHeaderCell("Ahorro", headerBg));
            table.AddHeaderCell(CreateHeaderCell("Balance", headerBg));

            table.AddCell(CreateCell($"{summary.MonthlyIncome:C2}"));
            table.AddCell(CreateCell($"{summary.MonthlyExpenses:C2}"));
            table.AddCell(CreateCell($"{summary.MonthlySavings:C2}"));
            table.AddCell(CreateCell($"{summary.TotalBalance:C2}"));

            document.Add(table);
            document.Add(new Paragraph("\n"));

            // 3. Gráficos (Renderizados en memoria)
            document.Add(new Paragraph("Tendencias de Ingresos vs Gastos")
                .SetFontSize(14)
                .SetBold()
                .SetFontColor(primaryColor));

            var chartImage = GenerateChartImage(transactions);
            if (chartImage != null)
            {
                var img = new Image(ImageDataFactory.Create(chartImage));
                img.SetAutoScale(true);
                document.Add(img);
            }
            
            document.Add(new Paragraph("\n"));

            // 4. Transacciones Recientes
            document.Add(new Paragraph("Últimas Transacciones (Top 20)")
                .SetFontSize(14)
                .SetBold()
                .SetFontColor(primaryColor));

            var txTable = new Table(UnitValue.CreatePercentArray(new float[] { 2, 4, 2, 2 })).UseAllAvailableWidth();
            txTable.AddHeaderCell(CreateHeaderCell("Fecha", headerBg));
            txTable.AddHeaderCell(CreateHeaderCell("Descripción", headerBg));
            txTable.AddHeaderCell(CreateHeaderCell("Categoría", headerBg));
            txTable.AddHeaderCell(CreateHeaderCell("Monto", headerBg));

            foreach (var tx in transactions.Take(20))
            {
                txTable.AddCell(CreateCell(tx.Date.ToString("dd/MM/yyyy")));
                txTable.AddCell(CreateCell(tx.Description));
                txTable.AddCell(CreateCell(tx.Category));
                
                var amountCell = CreateCell(tx.Amount.ToString("C2"));
                if (tx.IsIncome) amountCell.SetFontColor(new DeviceRgb(16, 185, 129)); // Green
                txTable.AddCell(amountCell);
            }

            document.Add(txTable);
            
            // Footer
            document.Add(new Paragraph("\nGenerado automáticamente por Finanzas Personal AI")
                .SetFontSize(8)
                .SetFontColor(ColorConstants.GRAY)
                .SetTextAlignment(TextAlignment.CENTER));
        }

        private Cell CreateHeaderCell(string text, DeviceRgb bg)
        {
            return new Cell().Add(new Paragraph(text))
                .SetBackgroundColor(bg)
                .SetFontColor(ColorConstants.WHITE)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetBold();
        }

        private Cell CreateCell(string text)
        {
            return new Cell().Add(new Paragraph(text))
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontSize(10);
        }

        private byte[] GenerateChartImage(List<Transaction> transactions)
        {
            var chartService = new ChartService();
            var chart = new SKCartesianChart
            {
                Width = 800,
                Height = 400,
                Series = chartService.GetIncomeExpenseSeries(transactions),
                XAxes = chartService.GetXAxes(),
                YAxes = chartService.GetYAxes(),
                Background = SKColors.White
            };

            using var image = chart.GetImage();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }

        public void GenerateFamilyOfficeReport(string filePath, FinancialSummary summary, List<Transaction> transactions, FinancialContext context)
        {
            using var writer = new PdfWriter(filePath);
            using var pdf = new PdfDocument(writer);
            using var document = new Document(pdf);

            var primaryColor = new DeviceRgb(99, 102, 241);
            var headerBg = new DeviceRgb(45, 45, 68);

            // Header
            document.Add(new Paragraph("FAMILY OFFICE REPORT")
                .SetFontSize(26)
                .SetBold()
                .SetFontColor(primaryColor)
                .SetTextAlignment(TextAlignment.CENTER));

            document.Add(new Paragraph($"Wealth OS Analysis - {DateTime.Now:MMMM yyyy}")
                .SetFontSize(14)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontColor(ColorConstants.GRAY));

            document.Add(new Paragraph("\n"));

            // Wealth OS Metrics Table
            document.Add(new Paragraph("Wealth OS Metrics")
                .SetFontSize(16)
                .SetBold()
                .SetFontColor(primaryColor));

            var table = new Table(UnitValue.CreatePercentArray(2)).UseAllAvailableWidth();
            
            // Extraer métricas del contexto (Dictionary)
            var runway = context.KeyMetrics.GetValueOrDefault("RunwayMonths", 0);
            var savingsRate = context.KeyMetrics.GetValueOrDefault("SavingsRateL3M", 0);

            AddMetricRow(table, "Net Worth", $"{summary.TotalBalance:C2}", headerBg);
            AddMetricRow(table, "Monthly Cash Flow", $"{summary.MonthlySavings:C2}", headerBg);
            AddMetricRow(table, "Savings Rate (L3M)", $"{savingsRate:F1}%", headerBg);
            AddMetricRow(table, "Runway (Survival)", $"{runway:F1} months", headerBg);
            
            document.Add(table);
            document.Add(new Paragraph("\n"));

            // Business Insights
            document.Add(new Paragraph("Business & Investment Opportunities")
                .SetFontSize(16)
                .SetBold()
                .SetFontColor(primaryColor));

            foreach(var idea in context.BusinessContext.EvaluatedModels.Take(3))
            {
                document.Add(new Paragraph($"• {idea.ModelName} ({idea.Status}) - ROI: {idea.PotentialRoi}%"));
            }
        }

        private void AddMetricRow(Table table, string label, string value, DeviceRgb bg)
        {
            table.AddCell(new Cell().Add(new Paragraph(label)).SetBold().SetBackgroundColor(bg).SetFontColor(ColorConstants.WHITE));
            table.AddCell(new Cell().Add(new Paragraph(value)).SetTextAlignment(TextAlignment.RIGHT));
        }
    }
}