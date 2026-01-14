using System;
using System.Collections.Generic;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class ChartService
    {
        public ISeries[] GetIncomeExpenseSeries(List<Transaction> transactions)
        {
            var now = DateTime.Now;
            var sixMonthsAgo = now.AddMonths(-5);
            var startDate = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1);

            // Filtrar transacciones de los últimos 6 meses
            var filtered = transactions
                .Where(t => t.Date >= startDate)
                .ToList();

            var incomeValues = new List<double>();
            var expenseValues = new List<double>();

            for (int i = 0; i < 6; i++)
            {
                var currentMonth = startDate.AddMonths(i);
                var monthTransactions = filtered.Where(t => t.Date.Year == currentMonth.Year && t.Date.Month == currentMonth.Month);
                
                incomeValues.Add((double)monthTransactions.Where(t => t.IsIncome).Sum(t => t.Amount));
                expenseValues.Add((double)monthTransactions.Where(t => !t.IsIncome).Sum(t => t.Amount));
            }

            return new ISeries[]
            {
                new LineSeries<double>
                {
                    Name = "Ingresos",
                    Values = incomeValues,
                    Stroke = new SolidColorPaint(SKColors.MediumSeaGreen) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 8,
                    GeometryStroke = new SolidColorPaint(SKColors.MediumSeaGreen) { StrokeThickness = 3 }
                },
                new LineSeries<double>
                {
                    Name = "Gastos",
                    Values = expenseValues,
                    Stroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 3 },
                    Fill = null,
                    GeometrySize = 8,
                    GeometryStroke = new SolidColorPaint(SKColors.IndianRed) { StrokeThickness = 3 }
                }
            };
        }

        public Axis[] GetXAxes()
        {
            var labels = new List<string>();
            var now = DateTime.Now;
            var sixMonthsAgo = now.AddMonths(-5);
            var startDate = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1);

            for (int i = 0; i < 6; i++)
            {
                labels.Add(startDate.AddMonths(i).ToString("MMM"));
            }

            return new Axis[]
            {
                new Axis
                {
                    Labels = labels,
                    LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                    TextSize = 12
                }
            };
        }

        public Axis[] GetYAxes()
        {
            return new Axis[]
            {
                new Axis
                {
                    LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                    TextSize = 12,
                    Labeler = value => value.ToString("C0")
                }
            };
        }

        public ISeries[] GetCategoryDistributionSeries(List<Transaction> transactions)
        {
            var expenses = transactions.Where(t => !t.IsIncome).ToList();
            
            if (!expenses.Any()) return Array.Empty<ISeries>();

            var grouped = expenses
                .GroupBy(t => t.Category)
                .Select(g => new { Category = g.Key, Amount = g.Sum(t => t.Amount) })
                .OrderByDescending(x => x.Amount)
                .Take(5) // Top 5 categorías
                .ToList();

            return grouped.Select(item => new PieSeries<double>
            {
                Name = item.Category,
                Values = new double[] { (double)item.Amount },
                ToolTipLabelFormatter = point => $"{point.Context.Series.Name}: {point.Coordinate.PrimaryValue:C2}"
            }).Cast<ISeries>().ToArray();
        }
    }
}