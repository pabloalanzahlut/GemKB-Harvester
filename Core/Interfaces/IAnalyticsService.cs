using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAnalyticsService
    {
        Task<decimal> CalculateSavingsRateAsync();
        Task<int> CalculateFinancialHealthScoreAsync();
        Task<IEnumerable<KeyValuePair<string, decimal>>> GetTopExpenseCategoriesAsync(int count = 5);
        Task<Dictionary<string, int>> GetSystemUsageStatsAsync();
    }
}