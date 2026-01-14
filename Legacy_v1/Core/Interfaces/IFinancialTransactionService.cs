using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GemKBHarvester.Core.Models;

namespace GemKBHarvester.Core.Interfaces
{
    public interface IFinancialTransactionService
    {
        Task<IEnumerable<FinancialTransaction>> GetAllAsync();
        Task<FinancialTransaction?> GetByIdAsync(Guid id);
        Task<Guid> AddAsync(FinancialTransaction transaction);
        Task UpdateAsync(FinancialTransaction transaction);
        Task DeleteAsync(Guid id);
        
        Task<IEnumerable<TransactionRule>> GetRulesAsync();
        Task AddRuleAsync(TransactionRule rule);
        Task ApplyRulesAsync();
        Task<string> SuggestCategoryAsync(FinancialTransaction transaction);
    }
}
