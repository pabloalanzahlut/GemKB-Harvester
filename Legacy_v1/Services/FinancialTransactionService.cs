using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using GemKBHarvester.Core.Interfaces;
using GemKBHarvester.Core.Models;
using GemKBHarvester.Infrastructure.Data;
using System.Text.RegularExpressions;

namespace GemKBHarvester.Services
{
    public class FinancialTransactionService : IFinancialTransactionService
    {
        private readonly AppDbContext _context;

        public FinancialTransactionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<FinancialTransaction>> GetAllAsync()
        {
            return await _context.Transactions.OrderByDescending(t => t.Date).ToListAsync();
        }

        public async Task<FinancialTransaction?> GetByIdAsync(Guid id)
        {
            return await _context.Transactions.FindAsync(id);
        }

        public async Task<Guid> AddAsync(FinancialTransaction transaction)
        {
            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();
            return transaction.Id;
        }

        public async Task UpdateAsync(FinancialTransaction transaction)
        {
            _context.Entry(transaction).State = EntityState.Modified;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var transaction = await _context.Transactions.FindAsync(id);
            if (transaction != null)
            {
                _context.Transactions.Remove(transaction);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<TransactionRule>> GetRulesAsync()
        {
            return await _context.TransactionRules.OrderBy(r => r.Priority).ToListAsync();
        }

        public async Task AddRuleAsync(TransactionRule rule)
        {
            _context.TransactionRules.Add(rule);
            await _context.SaveChangesAsync();
        }

        public async Task ApplyRulesAsync()
        {
            var transactions = await _context.Transactions.Where(t => !t.IsVerified).ToListAsync();
            var rules = await GetRulesAsync();

            foreach (var transaction in transactions)
            {
                var suggestion = await SuggestCategoryAsync(transaction, rules);
                if (suggestion != transaction.Category)
                {
                    transaction.Category = suggestion;
                    _context.Entry(transaction).State = EntityState.Modified;
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<string> SuggestCategoryAsync(FinancialTransaction transaction)
        {
            var rules = await GetRulesAsync();
            return await SuggestCategoryAsync(transaction, rules);
        }

        private async Task<string> SuggestCategoryAsync(FinancialTransaction transaction, IEnumerable<TransactionRule> rules)
        {
            foreach (var rule in rules)
            {
                bool match = false;
                if (rule.IsRegex)
                {
                    match = Regex.IsMatch(transaction.Description, rule.Pattern, RegexOptions.IgnoreCase);
                }
                else
                {
                    match = transaction.Description.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);
                }

                if (match)
                {
                    return rule.TargetCategory;
                }
            }

            return transaction.Category ?? "Uncategorized";
        }
    }
}
