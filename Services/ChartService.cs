// Simplified chart service for incremental build
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using FinanzasPersonal.Models;
using Models = FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IChartService
    {
        object GetIncomeExpenseSeries(List<Models.Transaction> transactions);
        object? GetXAxes();
        object? GetYAxes();
        object? GetCategoryDistributionSeries(List<Models.Transaction> transactions);
    }

    public class ChartService : IChartService, IDisposable
    {
        private readonly ILogger<ChartService> _logger;

        public ChartService(ILogger<ChartService>? logger = null)
        {
            _logger = logger ?? new LoggerFactory().CreateLogger<ChartService>();
        }

        public object GetIncomeExpenseSeries(List<Models.Transaction> transactions)
        {
            try
            {
                if (transactions == null || transactions.Count == 0)
                    return new { Income = 0m, Expenses = 0m, Net = 0m };

                var income = transactions.Where(t => t.IsIncome).Sum(t => t.Amount);
                var expenses = transactions.Where(t => !t.IsIncome).Sum(t => t.Amount);
                return new { Income = income, Expenses = expenses, Net = income - expenses };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ChartService: GetIncomeExpenseSeries failed");
                return new { Income = 0m, Expenses = 0m, Net = 0m };
            }
        }

        public object? GetXAxes()
        {
            return null; // simplified for incremental build
        }

        public object? GetYAxes()
        {
            return null; // simplified for incremental build
        }

        public object? GetCategoryDistributionSeries(List<Models.Transaction> transactions)
        {
            return null; // simplified for incremental build
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}
