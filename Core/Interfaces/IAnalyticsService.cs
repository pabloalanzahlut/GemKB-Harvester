using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAnalyticsService
    {
        // Métricas básicas
        Task<decimal> CalculateSavingsRateAsync();
        Task<int> CalculateFinancialHealthScoreAsync();
        Task<IEnumerable<KeyValuePair<string, decimal>>> GetTopExpenseCategoriesAsync(int count = 5);
        Task<Dictionary<string, int>> GetSystemUsageStatsAsync();
        
        // TENDENCIAS (NUEVO - 100%)
        Task<TrendAnalysis> GetTrendAnalysisAsync(int months = 12);
        Task<decimal> GetIncomeTrendAsync(int months);
        Task<decimal> GetExpenseTrendAsync(int months);
        Task<decimal> GetSavingsTrendAsync(int months);
        
        // PROYECCIONES (NUEVO - 100%)
        Task<FinancialProjection> GetFinancialProjectionAsync(int months = 12);
        Task<double> GetProjectedTimeToFireAsync();
        
        // ANÁLISIS COMPARATIVO (NUEVO - 100%)
        Task<ComparativeAnalysis> GetComparativeAnalysisAsync();
        Task<double> GetMonthOverMonthChangeAsync(string metric);
        Task<double> GetYearOverYearChangeAsync(string metric);
        
        // RESUMEN COMPLETO (NUEVO - 100%)
        Task<FinancialSummary> GetCompleteFinancialSummaryAsync();
    }
}