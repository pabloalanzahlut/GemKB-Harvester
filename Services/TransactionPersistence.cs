using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public static class TransactionPersistence
    {
        private static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FinanzasPersonal",
            "data"
        );

        private static readonly string TransactionsFile = Path.Combine(DataFolder, "transactions.json");

        public static IDashboardCache? Cache { get; set; }

        static TransactionPersistence()
        {
            Directory.CreateDirectory(DataFolder);
        }

        public static async Task SaveTransactionsAsync(List<Transaction> transactions)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(transactions, options);
            await File.WriteAllTextAsync(TransactionsFile, json);

            Cache?.InvalidateOnTransactionChange();
        }

        public static async Task<List<Transaction>> LoadTransactionsAsync()
        {
            if (!File.Exists(TransactionsFile))
                return new List<Transaction>();

            try
            {
                var json = await File.ReadAllTextAsync(TransactionsFile);
                if (string.IsNullOrWhiteSpace(json))
                    return new List<Transaction>();

                var options = new JsonSerializerOptions();
                var transactions = JsonSerializer.Deserialize<List<Transaction>>(json, options);
                return transactions ?? new List<Transaction>();
            }
            catch
            {
                return new List<Transaction>();
            }
        }
    }
}