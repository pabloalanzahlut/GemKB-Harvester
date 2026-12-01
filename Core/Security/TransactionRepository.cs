using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Services;

namespace FinanzasPersonal.Core.Data.Repositories
{
    public class TransactionRepository : IRepository<Transaction>
    {
        private readonly SqliteDataService _context;
        private readonly IDashboardCache? _cache;

        public TransactionRepository(SqliteDataService context, IDashboardCache? cache = null)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<IEnumerable<Transaction>> GetAllAsync()
        {
            return await _context.GetAllTransactionsAsync();
        }

        public async Task<Transaction?> GetByIdAsync(int id)
        {
            var all = await _context.GetAllTransactionsAsync();
            return all.Find(t => t.Id == id);
        }

        public async Task AddAsync(Transaction entity)
        {
            await _context.AddTransactionAsync(entity);
            _cache?.InvalidateOnTransactionChange();
        }

        public async Task UpdateAsync(Transaction entity)
        {
            await _context.UpdateTransactionAsync(entity);
            _cache?.InvalidateOnTransactionChange();
        }

        public async Task DeleteAsync(int id)
        {
            // TODO: Implementar Delete en SqliteDataService
            await Task.CompletedTask;
            _cache?.InvalidateOnTransactionChange();
        }
    }
}