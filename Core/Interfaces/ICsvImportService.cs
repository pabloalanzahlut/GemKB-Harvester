using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ICsvImportService
    {
        Task<(List<Transaction> Transactions, List<string> Duplicates, string BackupPath)> ImportTransactionsWithBackupAsync(string filePath);
        Task<List<Transaction>> ImportTransactionsAsync(string filePath);
    }
}
