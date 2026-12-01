using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class DuplicateDetectionService : IDuplicateDetectionService
    {
        private readonly HashSet<string> _seenHashes = new();
        private readonly List<DuplicateInfo> _duplicates = new();

        public DuplicateDetectionResult DetectDuplicates(IEnumerable<Transaction> newTransactions, IEnumerable<Transaction>? existingTransactions = null)
        {
            var result = new DuplicateDetectionResult();
            result.UniqueTransactions = new List<Transaction>();
            result.DuplicateTransactions = new List<Transaction>();

            _seenHashes.Clear();
            _duplicates.Clear();

            if (existingTransactions != null)
            {
                foreach (var transaction in existingTransactions)
                {
                    var hash = CalculateTransactionHash(transaction);
                    _seenHashes.Add(hash);
                }
            }

            foreach (var transaction in newTransactions)
            {
                var hash = CalculateTransactionHash(transaction);

                if (_seenHashes.Contains(hash))
                {
                    result.DuplicateTransactions.Add(transaction);
                    result.DuplicateCount++;
                    _duplicates.Add(new DuplicateInfo
                    {
                        Transaction = transaction,
                        Hash = hash,
                        Reason = "Duplicado exacto encontrado"
                    });
                }
                else
                {
                    _seenHashes.Add(hash);
                    result.UniqueTransactions.Add(transaction);
                    result.UniqueCount++;
                }
            }

            result.DuplicateDetails = _duplicates;
            result.IsSuccess = true;

            return result;
        }

        public string CalculateTransactionHash(Transaction transaction)
        {
            var input = $"{transaction.Date:yyyy-MM-dd}|{transaction.Amount}|{transaction.Description}|{transaction.Category}";

            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            var builder = new StringBuilder();

            foreach (var b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }

            return builder.ToString();
        }

        public bool IsDuplicate(Transaction newTransaction, IEnumerable<Transaction> existingTransactions)
        {
            var newHash = CalculateTransactionHash(newTransaction);

            return existingTransactions.Any(t => CalculateTransactionHash(t) == newHash);
        }

        public string GenerateTransactionSignature(Transaction transaction)
        {
            return $"{transaction.Date:yyyy-MM-dd}|{transaction.Amount:F2}|{transaction.Description}|{transaction.Category}";
        }
    }

    public class DuplicateDetectionResult
    {
        public bool IsSuccess { get; set; }
        public List<Transaction> UniqueTransactions { get; set; } = new();
        public List<Transaction> DuplicateTransactions { get; set; } = new();
        public int UniqueCount { get; set; }
        public int DuplicateCount { get; set; }
        public List<DuplicateInfo> DuplicateDetails { get; set; } = new();
        public string? ErrorMessage { get; set; }
    }

    public class DuplicateInfo
    {
        public Transaction Transaction { get; set; } = new();
        public string Hash { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}