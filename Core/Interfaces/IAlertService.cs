using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAlertService
    {
        event Action<FinancialAlert>? OnAlertTriggered;
        event Action? OnAlertsChanged;

        Task<List<AlertRule>> GetRulesAsync();
        Task SaveRuleAsync(AlertRule rule);
        Task DeleteRuleAsync(int ruleId);
        Task<List<FinancialAlert>> GetActiveAlertsAsync();
        Task<List<FinancialAlert>> GetAllAlertsAsync();
        Task DismissAlertAsync(Guid alertId);
        Task ClearAllAlertsAsync();
        Task<List<FinancialAlert>> EvaluateRulesAsync(List<Transaction> transactions);
    }
}
