using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class ChartService
    {
        // Micro-proceso: Generación de Series de Tendencias (Lineas)
        public ISeries[] GetTrendSeries(IEnumerable<Transaction> transactions)
        {
            try
            {
                if (transactions == null || !transactions.Any()) 
                    return Array.Empty<ISeries>();

                // Lógica de negocio: Agrupar últimos 6 meses
                var cutoff = DateTime.Now.AddMonths(-6);
                var filtered = transactions.Where(t => t.Date >= cutoff).ToList();

                var grouped = filtered
                    .GroupBy(t => new { t.Date.Year, t.Date.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g.Key.Month)
                    .Select(g => new
                    {
                        Income = g.Where(t => t.Type == TransactionType.Ingreso).Sum(t => t.Amount),
                        Expense = g.Where(t => t.Type == TransactionType.Gasto).Sum(t => t.Amount)
                    })
                    .ToList();

                return new ISeries[]
                {
                    new LineSeries<decimal>
                    {
                        Name = "Ingresos",
                        Values = grouped.Select(x => x.Income).ToArray(),
                        Stroke = new SolidColorPaint(SKColors.MediumSeaGreen) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryStroke = new SolidColorPaint(SKColors.MediumSeaGreen) { StrokeThickness = 3 }
                    },
                    new LineSeries<decimal>
                    {
                        Name = "Gastos",
                        Values = grouped.Select(x => x.Expense).ToArray(),
                        Stroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryStroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 3 }
                    }
                };
            }
            catch
            {
                // Fallback seguro ante error de renderizado
                return Array.Empty<ISeries>();
            }
        }

        // Micro-proceso: Generación de Distribución (Pie Chart)
        public ISeries[] GetCategorySeries(IEnumerable<Transaction> transactions)
        {
            try
            {
                if (transactions == null) return Array.Empty<ISeries>();

                var expenses = transactions.Where(t => t.Type == TransactionType.Gasto).ToList();
                if (!expenses.Any()) return Array.Empty<ISeries>();

                return expenses
                    .GroupBy(t => t.Category)
                    .Select(g => new PieSeries<decimal>
                    {
                        Name = g.Key,
                        Values = new decimal[] { g.Sum(t => t.Amount) },
                        DataLabelsSize = 12,
                        DataLabelsPaint = new SolidColorPaint(SKColors.White),
                        DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle,
                        ToolTipLabelFormatter = point => $"{point.Context.Series.Name}: {point.PrimaryValue:C}"
                    })
                    .ToArray();
            }
            catch
            {
                return Array.Empty<ISeries>();
            }
        }
    }
}