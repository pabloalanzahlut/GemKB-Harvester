using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Interfaces
{
    public interface IFinancialDataService
    {
        Task<List<Transaction>> GetAllTransactionsAsync();
        Task AddTransactionAsync(Transaction transaction);
        Task<List<ContextFile>> GetContextFilesAsync();
        Task AddContextFileAsync(ContextFile file);
    }
}
