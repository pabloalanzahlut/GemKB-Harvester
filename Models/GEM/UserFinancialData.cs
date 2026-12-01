namespace FinanzasPersonal.Models.GEM
{
    public class UserFinancialData
    {
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpenses { get; set; }
        public decimal TotalAssets { get; set; }
        public decimal TotalLiabilities { get; set; }
        public decimal EmergencyFund { get; set; }
        public int EmergencyFundMonths { get; set; }
        public decimal MonthlySavings { get; set; }
        public decimal SavingsRate { get; set; }
        public decimal NetWorth { get; set; }
        public decimal DebtToEquityRatio { get; set; }
        public int RiskTolerance { get; set; }
        public int InvestmentHorizonYears { get; set; }
        public List<string> FinancialGoals { get; set; } = new();
        public List<string> BehavioralBiases { get; set; } = new();
        public List<string> CurrentInvestments { get; set; } = new();
        public AssetAllocation CurrentAllocation { get; set; } = new();
        public int Age { get; set; }
        public string EmploymentStatus { get; set; } = string.Empty;
        public decimal PassiveIncomeMonthly { get; set; }
    }

    public class AssetAllocation
    {
        public decimal StocksPercent { get; set; }
        public decimal BondsPercent { get; set; }
        public decimal RealEstatePercent { get; set; }
        public decimal CashPercent { get; set; }
        public decimal GoldPercent { get; set; }
        public decimal CryptoPercent { get; set; }
        public decimal AlternativesPercent { get; set; }

        public decimal Total => StocksPercent + BondsPercent + RealEstatePercent + CashPercent + GoldPercent + CryptoPercent + AlternativesPercent;
    }
}
