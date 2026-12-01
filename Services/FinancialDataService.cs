using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Interfaces;

namespace FinanzasPersonal.Services
{
    public class FinancialDataService : IFinancialDataService
    {
        // Usamos la interfaz ITransactionService para desacoplar la implementación concreta de SQLite
        private readonly ITransactionService _transactionService;

        public FinancialDataService(ITransactionService transactionService)
        {
            _transactionService = transactionService;
        }

        public async Task<List<Transaction>> GetAllTransactionsAsync()
        {
            return await _transactionService.GetAllTransactionsAsync();
        }

        public async Task AddTransactionAsync(Transaction transaction)
        {
            await _transactionService.AddTransactionAsync(transaction);
        }

        public async Task<List<ContextFile>> GetContextFilesAsync()
        {
            return await Task.FromResult(new List<ContextFile>());
        }

        public async Task AddContextFileAsync(ContextFile file)
        {
            await Task.CompletedTask;
        }
    }
}
