namespace FinanzasPersonal.Models.GEM
{
    public class IPSDocument
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? LastModifiedDate { get; set; }
        public string Version { get; set; } = "1.0";
        
        public InvestmentObjectives Objectives { get; set; } = new();
        public RiskParameters RiskParameters { get; set; } = new();
        public AssetAllocationPolicy AllocationPolicy { get; set; } = new();
        public InvestmentGuidelines Guidelines { get; set; } = new();
        public TaxStrategy TaxStrategy { get; set; } = new();
        public MonitoringRebalancing Monitoring { get; set; } = new();
        public List<string> Certifications { get; set; } = new();
    }

    public class InvestmentObjectives
    {
        public string PrimaryGoal { get; set; } = string.Empty;
        public string SecondaryGoals { get; set; } = string.Empty;
        public decimal TargetReturn { get; set; }
        public int TimeHorizonYears { get; set; }
        public decimal RequiredMonthlyContribution { get; set; }
        public decimal TargetPortfolioValue { get; set; }
    }

    public class RiskParameters
    {
        public int RiskTolerance { get; set; }
        public decimal MaxDrawdown { get; set; }
        public decimal MaxVolatility { get; set; }
        public List<string> RiskConstraints { get; set; } = new();
        public StressTestResults StressTests { get; set; } = new();
    }

    public class StressTestResults
    {
        public decimal BaseCaseReturn { get; set; }
        public decimal AdverseCaseReturn { get; set; }
        public decimal CatastrophicCaseReturn { get; set; }
        public decimal ProbabilityBase { get; set; }
        public decimal ProbabilityAdverse { get; set; }
        public decimal ProbabilityCatastrophic { get; set; }
    }

    public class AssetAllocationPolicy
    {
        public TargetAllocation Targets { get; set; } = new();
        public decimal[] AllowableDeviations { get; set; } = new[] { -5m, 5m };
        public List<string> ApprovedAssets { get; set; } = new();
        public List<string> ProhibitedAssets { get; set; } = new();
        public decimal MinCashPercent { get; set; }
        public decimal MaxCryptoPercent { get; set; }
    }

    public class TargetAllocation
    {
        public decimal DomesticStocks { get; set; }
        public decimal InternationalStocks { get; set; }
        public decimal EmergingMarkets { get; set; }
        public decimal BondsGovernment { get; set; }
        public decimal BondsCorporate { get; set; }
        public decimal RealEstate { get; set; }
        public decimal Commodities { get; set; }
        public decimal CashEquivalents { get; set; }
        public decimal AlternativeInvestments { get; set; }
    }

    public class InvestmentGuidelines
    {
        public string Strategy { get; set; } = string.Empty;
        public List<string> Principles { get; set; } = new();
        public string RebalancingFrequency { get; set; } = "Cuatrimestral";
        public decimal MinTradeAmount { get; set; }
        public List<string> LiquidityRequirements { get; set; } = new();
    }

    public class TaxStrategy
    {
        public string Jurisdiction { get; set; } = string.Empty;
        public List<string> OptimizationStrategies { get; set; } = new();
        public string TaxLotMethod { get; set; } = "FIFO";
        public List<string> TaxDeferredAccounts { get; set; } = new();
    }

    public class MonitoringRebalancing
    {
        public string ReviewFrequency { get; set; } = "Cuatrimestral";
        public List<string> KPIs { get; set; } = new();
        public decimal TargetSharpeRatio { get; set; }
        public decimal TargetSortinoRatio { get; set; }
        public string PerformanceBenchmark { get; set; } = string.Empty;
    }

    public class OnePagePlan
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public string ExecutiveSummary { get; set; } = string.Empty;
        public FinancialSnapshot Snapshot { get; set; } = new();
        public GoalsSummary Goals { get; set; } = new();
        public StrategySummary Strategy { get; set; } = new();
        public ActionPlan WeeklyActions { get; set; } = new();
        public RiskSummary Risks { get; set; } = new();
        public NextReview NextReview { get; set; } = new();
    }

    public class FinancialSnapshot
    {
        public decimal NetWorth { get; set; }
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpenses { get; set; }
        public decimal MonthlySavings { get; set; }
        public decimal SavingsRate { get; set; }
        public decimal PassiveIncome { get; set; }
        public decimal DebtToIncome { get; set; }
    }

    public class GoalsSummary
    {
        public string ShortTerm { get; set; } = string.Empty;
        public string MediumTerm { get; set; } = string.Empty;
        public string LongTerm { get; set; } = string.Empty;
        public string FIRENumber { get; set; } = string.Empty;
        public string YearsToFIRE { get; set; } = string.Empty;
    }

    public class StrategySummary
    {
        public string Allocation { get; set; } = string.Empty;
        public string DCAFrequency { get; set; } = string.Empty;
        public string Vehicles { get; set; } = string.Empty;
        public string RebalancingRule { get; set; } = string.Empty;
    }

    public class ActionPlan
    {
        public List<string> ThisWeek { get; set; } = new();
        public List<string> ThisMonth { get; set; } = new();
        public List<string> ThisQuarter { get; set; } = new();
    }

    public class RiskSummary
    {
        public string OverallRisk { get; set; } = string.Empty;
        public string MainRisks { get; set; } = string.Empty;
        public string MitigationStrategy { get; set; } = string.Empty;
        public string EmergencyFundStatus { get; set; } = string.Empty;
    }

    public class NextReview
    {
        public DateTime Date { get; set; }
        public List<string> AgendaItems { get; set; } = new();
    }
}
