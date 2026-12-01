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
        public string Description { get; set; }
        public string Category { get; set; }
        public decimal Amount { get; set; }
        public TransactionType Type { get; set; }
        public bool IsCategorized { get; set; }
        public string Hash { get; set; }
    }
}