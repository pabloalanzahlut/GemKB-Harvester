using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface ITransactionService
    {
        Task<TransactionOperationResult> AddTransactionAsync(Transaction transaction);
        Task<ImportOperationResult> ImportTransactionsAsync(string filePath);
        Task<List<Transaction>> LoadTransactionsAsync();
        Task<List<Transaction>> GetAllTransactionsAsync();
        Task<bool> SaveTransactionsAsync(List<Transaction> transactions);
        Task<TransactionOperationResult> UpdateTransactionAsync(int transactionId, Transaction updatedTransaction);
        Task<TransactionOperationResult> DeleteTransactionAsync(int transactionId);
    }
}