using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public class AdvancedAnalyticsService
    {
        private readonly SqliteDataService _dataService;

        public AdvancedAnalyticsService(SqliteDataService dataService)
        {
            _dataService = dataService;
        }

        /// <summary>
        /// Genera una predicción de flujo de caja usando Suavizado Exponencial Doble (Holt's Method).
        /// Es una alternativa robusta y simplificada a ARIMA para series temporales financieras con tendencia.
        /// </summary>
        public async Task<List<PredictionDataPoint>> PredictCashFlowAsync(int monthsToPredict)
        {
            var history = await GetHistoricalNetWorthAsync();
            if (history.Count < 2) return new List<PredictionDataPoint>();

            var predictions = new List<PredictionDataPoint>();
            
            // Holt's Linear Trend Method parameters
            double alpha = 0.3; // Level smoothing
            double beta = 0.1;  // Trend smoothing

            // Initialization
            double level = history[0].Value;
            double trend = history[1].Value - history[0].Value;
            var lastDate = history.Last().Date;

            // Training (Fit model to history)
            foreach (var point in history.Skip(1))
            {
                double lastLevel = level;
                level = alpha * point.Value + (1 - alpha) * (level + trend);
                trend = beta * (level - lastLevel) + (1 - beta) * trend;
            }

            // Forecasting
            for (int i = 1; i <= monthsToPredict; i++)
            {
                double forecast = level + i * trend;
                // Simple confidence interval based on historical volatility proxy
                double stdDev = history.Select(h => h.Value).Average() * 0.05; // 5% proxy
                double margin = 1.96 * stdDev * Math.Sqrt(i); // Expanding uncertainty

                predictions.Add(new PredictionDataPoint
                {
                    Date = lastDate.AddMonths(i),
                    Value = forecast,
                    LowerBound = forecast - margin,
                    UpperBound = forecast + margin
                });
            }

            return predictions;
        }

        public async Task<ScenarioResult> RunWhatIfScenarioAsync(ScenarioConfig config)
        {
            var summary = await _dataService.GetFinancialSummaryAsync();
            var result = new ScenarioResult { ScenarioName = config.Name };
            
            double currentNetWorth = summary.TotalBalance;
            double monthlyIncome = summary.MonthlyIncome * (1 + config.IncomeAdjustmentPercentage / 100.0);
            double monthlyExpenses = summary.MonthlyExpenses * (1 + config.ExpenseAdjustmentPercentage / 100.0);
            
            var currentDate = DateTime.Now;

            for (int i = 1; i <= config.Years * 12; i++)
            {
                // Apply inflation annually
                if (i % 12 == 0)
                {
                    monthlyExpenses *= (1 + config.InflationRate / 100.0);
                    monthlyIncome *= (1 + config.InflationRate / 100.0 * 0.5); // Income usually lags inflation
                }

                double monthlySavings = monthlyIncome - monthlyExpenses;
                currentNetWorth += monthlySavings;

                // Add investment return (simplified monthly compounding of 5% annual base)
                currentNetWorth *= (1 + 0.05 / 12.0);

                if (i % 3 == 0) // Record quarterly to save space
                {
                    result.NetWorthTrajectory.Add(new PredictionDataPoint
                    {
                        Date = currentDate.AddMonths(i),
                        Value = currentNetWorth
                    });
                }
            }

            result.FinalNetWorth = currentNetWorth;
            return result;
        }

        public FireSimulationResult RunFireMonteCarlo(FireMonteCarloConfig config)
        {
            var result = new FireSimulationResult();
            var rand = new Random();
            var finalBalances = new List<double>();
            var trajectories = new List<double[]>();

            for (int sim = 0; sim < config.Simulations; sim++)
            {
                double balance = config.CurrentPortfolio;
                var path = new double[config.Years + 1];
                path[0] = balance;

                for (int year = 1; year <= config.Years; year++)
                {
                    // Geometric Brownian Motion for market return
                    double u1 = 1.0 - rand.NextDouble();
                    double u2 = 1.0 - rand.NextDouble();
                    double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
                    
                    double annualReturn = (config.MeanReturn / 100.0) + (config.Volatility / 100.0) * randStdNormal;
                    
                    balance = balance * (1 + annualReturn) + config.AnnualSavings;
                    path[year] = balance;
                }

                finalBalances.Add(balance);
                trajectories.Add(path);
            }

            finalBalances.Sort();
            result.SuccessRate = (double)finalBalances.Count(b => b > 0) / config.Simulations * 100;
            
            // Extract percentiles for paths
            // Simplified: Just taking end points for now, in full UI we'd map all years
            // For the chart, we'll generate 3 representative paths based on final outcome ranking
            var sortedTrajectories = trajectories.OrderBy(t => t.Last()).ToList();
            
            result.PessimisticPath = sortedTrajectories[(int)(config.Simulations * 0.1)].ToList();
            result.MedianPath = sortedTrajectories[(int)(config.Simulations * 0.5)].ToList();
            result.OptimisticPath = sortedTrajectories[(int)(config.Simulations * 0.9)].ToList();

            return result;
        }

        private async Task<List<PredictionDataPoint>> GetHistoricalNetWorthAsync()
        {
            // In a real app, this would query historical snapshots. 
            // For now, we simulate history based on current transactions to bootstrap the model.
            var transactions = await _dataService.GetAllTransactionsAsync();
            var history = new List<PredictionDataPoint>();
            
            // Group by month
            var monthly = transactions
                .GroupBy(t => new DateTime(t.Date.Year, t.Date.Month, 1))
                .OrderBy(g => g.Key)
                .ToList();

            double cumulative = 0;
            foreach (var month in monthly)
            {
                decimal netFlow = month.Sum(t => t.IsIncome ? t.Amount : -t.Amount);
                cumulative += netFlow;
                history.Add(new PredictionDataPoint { Date = month.Key, Value = cumulative });
            }

            // If no history, seed dummy data
            if (!history.Any())
            {
                var now = DateTime.Now;
                history.Add(new PredictionDataPoint { Date = now.AddMonths(-3), Value = 10000 });
                history.Add(new PredictionDataPoint { Date = now.AddMonths(-2), Value = 11000 });
                history.Add(new PredictionDataPoint { Date = now.AddMonths(-1), Value = 12500 });
            }

            return history;
        }
    }
}