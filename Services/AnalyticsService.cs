using System;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Interfaces;

namespace FinanzasPersonal.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly IFinancialDataService _dataService;

        public AnalyticsService(IFinancialDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<FinancialSummary> GetSummaryAsync()
        {
            var transactions = await _dataService.GetAllTransactionsAsync();

            var income = transactions.Where(t => t.Type == TransactionType.Ingreso).Sum(t => t.Amount);
            var expenses = transactions.Where(t => t.Type == TransactionType.Gasto).Sum(t => t.Amount);
            var netSavings = income - expenses;
            var savingsRate = income > 0 ? netSavings / income : 0;

            return new FinancialSummary
            {
                TotalIncome = income,
                TotalExpenses = expenses,
                NetSavings = netSavings,
                SavingsRate = savingsRate,
                CashFlow = netSavings,
                DebtToEquityRatio = 0.0m, // Pendiente de implementar servicio de Activos/Pasivos
                HealthScore = savingsRate > 0.2m ? 85 : 60 // Lógica simplificada de ejemplo
            };
        }
    }
}
