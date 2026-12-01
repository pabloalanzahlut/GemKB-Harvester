using System.Collections.Generic;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IDuplicateDetectionService
    {
        DuplicateDetectionResult DetectDuplicates(IEnumerable<Transaction> newTransactions, IEnumerable<Transaction>? existingTransactions = null);
        string CalculateTransactionHash(Transaction transaction);
        bool IsDuplicate(Transaction newTransaction, IEnumerable<Transaction> existingTransactions);
        string GenerateTransactionSignature(Transaction transaction);
    }
}