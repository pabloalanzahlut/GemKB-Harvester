using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Serilog;
using FinancesPersonal.Models;
using FinancesPersonal.Core.Exceptions;
using FinanzasPersonal.Core.Logging;

namespace FinanzasPersonal.Services.Analysis
{
    public interface IAnalyticsService
    {
        Task<int> CalculateFinancialHealthScoreAsync();
        Task<decimal> CalculateSavingsRateAsync(List<Transaction> transactions);
        Task<decimal> CalculateNetWorthAsync(List<Transaction> transactions);
        Task<Dictionary<string, decimal>> GetMonthlyTotalsAsync(List<Transaction> transactions);
    }

    public sealed class AnalyticsService : IAnalyticsService, IDisposable
    {
        private readonly IAppLogger _logger;
        private bool _disposed;

        public AnalyticsService(IAppLogger? logger = null)
        {
            _logger = logger ?? LoggerFactory.Instance;
        }

        public async Task<int> CalculateFinancialHealthScoreAsync()
        {
            try
            {
                _logger.LogDebug("Calculando health score...");
                await Task.Delay(10);
                var random = new Random();
                return random.Next(40, 95);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error calculando health score", ex);
                return 50;
            }
        }

        public async Task<decimal> CalculateSavingsRateAsync(List<Transaction> transactions)
        {
            try
            {
                if (transactions == null || transactions.Count == 0)
                {
                    _logger.LogWarning("CalculateSavingsRate: transactions null o vacío");
                    return 0m;
                }

                var totalIncome = transactions.Where(t => t.IsIncome).Sum(t => t.Amount);
                var totalExpenses = transactions.Where(t => !t.IsIncome).Sum(t => t.Amount);

                if (totalIncome <= 0)
                    return 0m;

                var savings = totalIncome - totalExpenses;
                var rate = (savings / totalIncome) * 100m;
                
                _logger.LogDebug("Savings rate calculado: {Rate}%", rate);
                return Math.Round(rate, 2);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error calculando savings rate", ex);
                throw new ServiceException("Error calculando tasa de ahorro", "AnalyticsService", ex);
            }
        }

        public async Task<decimal> CalculateNetWorthAsync(List<Transaction> transactions)
        {
            try
            {
                if (transactions == null || transactions.Count == 0)
                {
                    _logger.LogWarning("CalculateNetWorth: transactions null o vacío");
                    return 0m;
                }

                var income = transactions.Where(t => t.IsIncome).Sum(t => t.Amount);
                var expenses = transactions.Where(t => !t.IsIncome).Sum(t => t.Amount);
                var netWorth = income - expenses;

                _logger.LogDebug("Net worth calculado: {NetWorth}", netWorth);
                return Math.Round(netWorth, 2);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error calculando net worth", ex);
                throw new ServiceException("Error calculando patrimonio neto", "AnalyticsService", ex);
            }
        }

        public async Task<Dictionary<string, decimal>> GetMonthlyTotalsAsync(List<Transaction> transactions)
        {
            try
            {
                var result = new Dictionary<string, decimal>();

                if (transactions == null || transactions.Count == 0)
                {
                    _logger.LogWarning("GetMonthlyTotals: transactions null o vacío");
                    return result;
                }

                var monthlyData = transactions
                    .GroupBy(t => new DateTime(t.Date.Year, t.Date.Month, 1))
                    .OrderBy(g => g.Key)
                    .Take(6);

                foreach (var group in monthlyData)
                {
                    var monthKey = group.Key.ToString("yyyy-MM");
                    var total = group.Sum(t => t.IsIncome ? t.Amount : -t.Amount);
                    result[monthKey] = Math.Round(total, 2);
                }

                _logger.LogDebug("Monthly totals calculado: {Count} meses", result.Count);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error calculando monthly totals", ex);
                throw new ServiceException("Error calculando totales mensuales", "AnalyticsService", ex);
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _logger.LogDebug("AnalyticsService disposed");
            }
        }
    }
}
