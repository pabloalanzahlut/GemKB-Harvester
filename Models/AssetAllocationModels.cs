using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public enum AssetType
    {
        ETF,
        Bond,
        Crypto,
        Cash,
        Stock,
        RealEstate,
        Other
    }

    public enum RebalancingActionType
    {
        Buy,
        Sell,
        Hold
    }

    public enum RiskLevel
    {
        Conservative,
        Moderate,
        Aggressive,
        Speculative
    }

    public class PortfolioAsset
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public AssetType Type { get; set; }
        public string? Category { get; set; }
        public decimal TargetAllocation { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal? CostBasis { get; set; }
        public decimal? Quantity { get; set; }
        public DateTime AcquisitionDate { get; set; }
        public string? Notes { get; set; }
        public bool IsCoreHolding { get; set; } = true;
        public bool AutoRebalance { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }

    public class RebalancingAction
    {
        public string Symbol { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public AssetType Type { get; set; }
        public decimal CurrentPercentage { get; set; }
        public decimal TargetPercentage { get; set; }
        public RebalancingActionType Action { get; set; }
        public decimal Deviation { get; set; }
        public decimal ActionAmount { get; set; }
    }

    public class MonteCarloResult
    {
        public List<double> Percentile10 { get; set; } = new();
        public List<double> Percentile50 { get; set; } = new();
        public List<double> Percentile90 { get; set; } = new();
        public int Years { get; set; }
        public int Simulations { get; set; }
        public double ExpectedReturn { get; set; }
        public double Volatility { get; set; }
    }

    public class SharpeRatioResult
    {
        public double Ratio { get; set; }
        public double PortfolioReturn { get; set; }
        public double PortfolioRisk { get; set; }
        public double RiskFreeRate { get; set; }
        public string Rating { get; set; } = "N/A"; // Poor, Good, Excellent
    }

    public class PortfolioAnalysis
    {
        public DateTime AnalysisDate { get; set; } = DateTime.Now;
        public decimal TotalPortfolioValue { get; set; }
        public decimal TotalInvested { get; set; }
        public decimal TotalUnrealizedPnL { get; set; }
        public decimal TotalUnrealizedPnLPercentage { get; set; }
        
        public decimal CurrentETFPercentage { get; set; }
        public decimal CurrentBondPercentage { get; set; }
        public decimal CurrentCryptoPercentage { get; set; }
        public decimal CurrentCashPercentage { get; set; }
        public decimal CurrentOtherPercentage { get; set; }
        
        public RiskLevel RiskLevel { get; set; }
        public int HealthScore { get; set; }
        public bool NeedsRebalancing { get; set; }
        public List<RebalancingAction> RebalancingActions { get; set; } = new();

        // Advanced Analytics
        public MonteCarloResult? MonteCarlo { get; set; }
        public SharpeRatioResult? SharpeRatio { get; set; }
    }
}