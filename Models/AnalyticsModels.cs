using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class PredictionDataPoint
    {
        public DateTime Date { get; set; }
        public double Value { get; set; }
        public double LowerBound { get; set; }
        public double UpperBound { get; set; }
    }

    public class ScenarioConfig
    {
        public string Name { get; set; } = "Escenario Personalizado";
        public double IncomeAdjustmentPercentage { get; set; } = 0; // e.g., 10 for +10%
        public double ExpenseAdjustmentPercentage { get; set; } = 0;
        public double InflationRate { get; set; } = 3.0;
        public int Years { get; set; } = 5;
    }

    public class ScenarioResult
    {
        public string ScenarioName { get; set; } = string.Empty;
        public List<PredictionDataPoint> NetWorthTrajectory { get; set; } = new();
        public double FinalNetWorth { get; set; }
    }

    public class FireMonteCarloConfig
    {
        public double CurrentPortfolio { get; set; }
        public double AnnualSavings { get; set; }
        public double MeanReturn { get; set; } = 7.0; // 7%
        public double Volatility { get; set; } = 15.0; // 15%
        public double WithdrawalRate { get; set; } = 4.0; // 4% Rule
        public int Years { get; set; } = 30;
        public int Simulations { get; set; } = 1000;
    }

    public class FireSimulationResult
    {
        public double SuccessRate { get; set; } // % of simulations ending > 0
        public List<double> MedianPath { get; set; } = new();
        public List<double> PessimisticPath { get; set; } = new(); // 10th percentile
        public List<double> OptimisticPath { get; set; } = new(); // 90th percentile
    }
}