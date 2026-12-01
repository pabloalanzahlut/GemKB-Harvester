using System.Collections.Generic;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IFinancialEngine
    {
        decimal CalculateNetCashFlow(IEnumerable<Transaction> transactions);
        decimal CalculateSavingsRate(IEnumerable<Transaction> transactions, decimal totalIncome);
        decimal CalculateDebtToAssetRatio(decimal totalAssets, decimal totalLiabilities);
        decimal CalculateTotalIncome(IEnumerable<Transaction> transactions);
        decimal CalculateTotalExpenses(IEnumerable<Transaction> transactions);
        Dictionary<string, decimal> CalculateExpensesByCategory(IEnumerable<Transaction> transactions);
        Dictionary<string, decimal> CalculateIncomeByCategory(IEnumerable<Transaction> transactions);
        FinancialSummary GenerateFinancialSummary(IEnumerable<Transaction> transactions);
        double CalculateHealthScore(IEnumerable<Transaction> transactions);
    }
}