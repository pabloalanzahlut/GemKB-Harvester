using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Core.Models;

namespace GemKBHarvester.Services
{
    public class HeuristicFinancialEngine
    {
        public string Analyze(IEnumerable<FinancialTransaction> transactions)
        {
            if (!transactions.Any()) return "No hay suficientes datos para un análisis heurístico.";

            var sb = new StringBuilder();
            sb.AppendLine("--- ANÁLISIS HEURISTICO DE FALLBACK ---");
            
            var now = DateTime.Now;
            var monthTransactions = transactions.Where(t => t.Date.Month == now.Month && t.Date.Year == now.Year).ToList();
            
            if (!monthTransactions.Any()) return "No hay transacciones este mes.";

            decimal totalIncome = monthTransactions.Where(t => t.Amount > 0).Sum(t => t.Amount);
            decimal totalExpense = Math.Abs(monthTransactions.Where(t => t.Amount < 0).Sum(t => t.Amount));

            // Rule 1: Savings Ratio
            if (totalIncome > 0)
            {
                decimal savingsRatio = (totalIncome - totalExpense) / totalIncome;
                sb.AppendLine($"- Ratio de Ahorro: {savingsRatio:P2}");
                if (savingsRatio < 0.1m) sb.AppendLine("  ⚠️ ALERTA: Tu ahorro es menor al 10%. Considera reducir gastos hormiga.");
                else if (savingsRatio > 0.3m) sb.AppendLine("  ✅ EXCELENTE: Tu tasa de ahorro es superior al 30%.");
            }

            // Rule 2: Category Concentration
            var categoryTotals = monthTransactions.Where(t => t.Amount < 0)
                .GroupBy(t => t.Category)
                .Select(g => new { Category = g.Key, Total = Math.Abs(g.Sum(t => t.Amount)) })
                .OrderByDescending(x => x.Total);

            var topCategory = categoryTotals.FirstOrDefault();
            if (topCategory != null && totalExpense > 0)
            {
                decimal concentration = topCategory.Total / totalExpense;
                if (concentration > 0.4m)
                {
                    sb.AppendLine($"- Concentración: Gastas el {concentration:P0} en '{topCategory.Category}'.");
                    sb.AppendLine("  💡 TIP: Revisa si puedes optimizar este rubro.");
                }
            }

            // Rule 3: Spending Velocity
            var last7Days = transactions.Where(t => t.Date >= now.AddDays(-7) && t.Amount < 0).Sum(t => Math.Abs(t.Amount));
            decimal dailyAvg = last7Days / 7;
            sb.AppendLine($"- Gasto Diario (7d): ${dailyAvg:N2}");

            // Rule 4: Anomalous Expense
            var bigItems = monthTransactions.Where(t => Math.Abs(t.Amount) > totalExpense * 0.5m && t.Amount < 0);
            foreach (var item in bigItems)
            {
                sb.AppendLine($"  🚩 GASTO MAYOR: Detectada compra de ${Math.Abs(item.Amount):N2} ({item.Description}). Representa el 50% de tu gasto mensual.");
            }

            return sb.ToString();
        }
    }
}
