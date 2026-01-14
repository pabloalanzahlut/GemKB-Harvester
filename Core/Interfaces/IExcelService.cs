using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IExcelService
    {
        Task<IEnumerable<Transaction>> ImportTransactionsAsync(string filePath);
        Task ExportTransactionsAsync(string filePath, IEnumerable<Transaction> transactions);
        Task<string> ExtractFinancialContextAsync(string filePath);
        Task<BusinessContext> ExtractBusinessContextAsync(string filePath);
    }
}