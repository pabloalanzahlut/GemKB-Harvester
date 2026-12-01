using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IFinancialDataService
    {
        // Métodos básicos
        Task<IEnumerable<Transaction>> GetAllTransactionsAsync();
        Task<IEnumerable<Transaction>> GetTransactionsAsync(int page, int pageSize);
        Task<int> GetTotalCountAsync();
        Task AddTransactionAsync(Transaction transaction);
        Task<IEnumerable<ContextFile>> GetAllContextFilesAsync();
        Task AddContextFileAsync(ContextFile file);
        
        // Módulo 1: Diagnóstico Inicial
        Task<FinancialHealthReport> GetFinancialHealthReportAsync();
        
        // Módulo 2: Cash Flow
        Task<CashFlowAnalysis> GetCashFlowAnalysisAsync(int months = 6);
        
        // Módulo 6: FIRE Progress
        Task<FireProgressReport> GetFireProgressAsync(double targetAnnualIncome = 40000);
        
        // Módulo 11: KPIs
        Task<Dictionary<string, object>> GetKeyPerformanceIndicatorsAsync();
        Task<IEnumerable<CategorySummary>> GetExpenseBreakdownAsync(int topN = 10);
        
        // PROYECCIONES (NUEVO - 100%)
        Task<FinancialProjection> GetFinancialProjectionAsync(int months = 12);
        Task<List<MonthlyProjection>> GetMonthlyProjectionsAsync(int months = 12);
        
        // TENDENCIAS (NUEVO - 100%)
        Task<TrendAnalysis> GetTrendAnalysisAsync(int months = 12);
        
        // ANÁLISIS COMPARATIVO (NUEVO - 100%)
        Task<ComparativeAnalysis> GetComparativeAnalysisAsync();
        
        // MÉTODO COMPLETO
        Task<FinancialSummary> GetCompleteFinancialSummaryAsync();
        Task<FinancialSummary> GetFinancialSummaryAsync();
    }
}