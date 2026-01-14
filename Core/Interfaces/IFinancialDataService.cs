using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IFinancialDataService
    {
        Task<IEnumerable<Transaction>> GetAllTransactionsAsync();
        Task<IEnumerable<Transaction>> GetTransactionsAsync(int page, int pageSize);
        Task<int> GetTotalCountAsync();
        Task AddTransactionAsync(Transaction transaction);
        Task<IEnumerable<ContextFile>> GetAllContextFilesAsync();
        Task AddContextFileAsync(ContextFile file);
    }
}