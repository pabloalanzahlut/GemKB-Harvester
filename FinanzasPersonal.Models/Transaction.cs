// Minimal domain model for financial transactions
// Adapted for incremental build and modular micro-proc execution
// Precisión Monetaria: Uso estricto de decimal (128-bit) - Prohibido double/float
using System;

namespace FinanzasPersonal.Models
{
    public enum TransactionType
    {
        Ingreso,
        Gasto,
        Transferencia
    }

    public class Transaction
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? SubCategory { get; set; }
        public bool IsIncome { get; set; }
        public bool IsTransfer { get; set; }
        public string? TransactionHash { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? SourceFile { get; set; }
        public string? SourceSheet { get; set; }

        public TransactionType Type
        {
            get => IsTransfer ? TransactionType.Transferencia : (IsIncome ? TransactionType.Ingreso : TransactionType.Gasto);
            set
            {
                IsTransfer = value == TransactionType.Transferencia;
                IsIncome = value == TransactionType.Ingreso;
            }
        }
    }
}
