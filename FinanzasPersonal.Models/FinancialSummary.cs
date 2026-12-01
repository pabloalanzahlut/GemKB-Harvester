namespace FinanzasPersonal.Models
{
    public class FinancialSummary
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetSavings { get; set; }
        public decimal SavingsRate { get; set; }
        public decimal CashFlow { get; set; }
        public decimal DebtToEquityRatio { get; set; }
        public double HealthScore { get; set; }
    }
}
