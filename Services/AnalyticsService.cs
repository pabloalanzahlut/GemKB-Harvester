using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly IFinancialDataService _dataService;

        public AnalyticsService(IFinancialDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<decimal> CalculateSavingsRateAsync()
        {
            var txs = await _dataService.GetAllTransactionsAsync();
            var income = txs.Where(t => t.Amount > 0).Sum(t => t.Amount);
            var expenses = txs.Where(t => t.Amount < 0).Sum(t => Math.Abs(t.Amount));

            if (income == 0) return 0;
            return ((income - expenses) / income) * 100;
        }

        public async Task<int> CalculateFinancialHealthScoreAsync()
        {
            var rate = await CalculateSavingsRateAsync();
            // Heurística simple de BI: 0-100
            // Tasa de ahorro > 20% -> +40 pts
            // Tasa de ahorro > 50% -> +30 pts
            // Balance positivo -> +30 pts
            
            int score = 0;
            if (rate > 0) score += 30;
            if (rate > 10) score += 20;
            if (rate > 20) score += 20;
            if (rate > 50) score += 30;
            
            return Math.Min(100, score);
        }

        public async Task<IEnumerable<KeyValuePair<string, decimal>>> GetTopExpenseCategoriesAsync(int count = 5)
        {
            var txs = await _dataService.GetAllTransactionsAsync();
            return txs.Where(t => t.Amount < 0)
                      .GroupBy(t => t.Category)
                      .Select(g => new KeyValuePair<string, decimal>(g.Key, g.Sum(t => Math.Abs(t.Amount))))
                      .OrderByDescending(kv => kv.Value)
                      .Take(count);
        }

        public async Task<Dictionary<string, int>> GetSystemUsageStatsAsync()
        {
            var txCount = await _dataService.GetTotalCountAsync();
            var files = await _dataService.GetAllContextFilesAsync();
            
            return new Dictionary<string, int>
            {
                { "Total Transactions", txCount },
                { "Context Files", (files as IEnumerable<object>)?.Count() ?? 0 },
                { "Knowledge Base Entries", 0 } // Placeholder para futura implementación
            };
        }
    }
}