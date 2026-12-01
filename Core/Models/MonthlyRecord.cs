using System;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Registro mensual de datos financieros
    /// </summary>
    public class MonthlyRecord
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal Income { get; set; }
        public decimal Expenses { get; set; }
        public decimal Savings { get; set; }
        public decimal SavingsRate { get; set; }
        public int TransactionCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public MonthlyRecord()
        {
            CreatedAt = DateTime.UtcNow;
        }
    }
}
