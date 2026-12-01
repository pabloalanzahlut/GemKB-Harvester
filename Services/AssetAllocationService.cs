using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Models;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    public class AssetAllocationService : IAssetAllocationService
    {
        private readonly SqliteDataService _dataService;

        public AssetAllocationService(SqliteDataService dataService)
        {
            _dataService = dataService;
        }

        public async Task<List<PortfolioAsset>> GetAssetsAsync()
        {
            return await _dataService.GetPortfolioAssetsAsync();
        }

        public async Task AddAssetAsync(PortfolioAsset asset)
        {
            await _dataService.AddPortfolioAssetAsync(asset);
        }

        public async Task DeleteAssetAsync(int id)
        {
            await _dataService.DeletePortfolioAssetAsync(id);
        }

        public PortfolioAnalysis AnalyzePortfolio(List<PortfolioAsset> assets)
        {
            var analysis = new PortfolioAnalysis
            {
                AnalysisDate = DateTime.Now,
                RebalancingActions = new List<RebalancingAction>()
            };

            if (assets == null || !assets.Any()) return analysis;

            analysis.TotalPortfolioValue = assets.Sum(a => a.CurrentValue);
            analysis.TotalInvested = assets.Sum(a => (a.CostBasis ?? 0) * (a.Quantity ?? 0));
            
            if (analysis.TotalInvested > 0)
            {
                analysis.TotalUnrealizedPnL = analysis.TotalPortfolioValue - analysis.TotalInvested;
                analysis.TotalUnrealizedPnLPercentage = (analysis.TotalUnrealizedPnL / analysis.TotalInvested) * 100;
            }

            // Calcular porcentajes actuales por tipo
            var assetsByType = assets.GroupBy(a => a.Type);
            
            foreach (var group in assetsByType)
            {
                var typeValue = group.Sum(a => a.CurrentValue);
                var percentage = (typeValue / analysis.TotalPortfolioValue) * 100;

                switch (group.Key)
                {
                    case AssetType.ETF: analysis.CurrentETFPercentage = percentage; break;
                    case AssetType.Bond: analysis.CurrentBondPercentage = percentage; break;
                    case AssetType.Crypto: analysis.CurrentCryptoPercentage = percentage; break;
                    case AssetType.Cash: analysis.CurrentCashPercentage = percentage; break;
                    default: analysis.CurrentOtherPercentage += percentage; break;
                }
            }

            // Reglas Wealth OS
            // 1. Crypto Rule: Max 5%
            if (analysis.CurrentCryptoPercentage > 5.0m)
            {
                analysis.RiskLevel = RiskLevel.Speculative;
                analysis.RebalancingActions.Add(new RebalancingAction
                {
                    Symbol = "CRYPTO-AGG",
                    Name = "Total Crypto Exposure",
                    Type = AssetType.Crypto,
                    CurrentPercentage = analysis.CurrentCryptoPercentage,
                    TargetPercentage = 5.0m,
                    Action = RebalancingActionType.Sell,
                    Deviation = analysis.CurrentCryptoPercentage - 5.0m,
                    ActionAmount = (analysis.CurrentCryptoPercentage - 5.0m) / 100 * analysis.TotalPortfolioValue
                });
            }
            else
            {
                analysis.RiskLevel = RiskLevel.Moderate;
            }

            // Calcular Health Score (Simplificado)
            // 100 puntos base. Restar puntos por desviaciones grandes o reglas rotas.
            int score = 100;
            if (analysis.CurrentCryptoPercentage > 5) score -= 20;
            if (analysis.CurrentCashPercentage > 30) score -= 10; // Demasiado cash drag
            
            analysis.HealthScore = Math.Max(0, score);
            analysis.NeedsRebalancing = analysis.RebalancingActions.Any();

            // Advanced Analytics
            analysis.SharpeRatio = CalculateSharpeRatio(assets);
            analysis.MonteCarlo = RunMonteCarloSimulation(assets, analysis.TotalPortfolioValue);

            return analysis;
        }

        private SharpeRatioResult CalculateSharpeRatio(List<PortfolioAsset> assets)
        {
            if (!assets.Any()) return new SharpeRatioResult();

            // Supuestos simplificados de mercado (Anualizados)
            // En producción, esto vendría de una API de datos históricos
            double riskFreeRate = 0.03; // 3%
            
            double weightedReturn = 0;
            double weightedVol = 0;
            decimal totalValue = assets.Sum(a => a.CurrentValue);

            if (totalValue == 0) return new SharpeRatioResult();

            foreach (var asset in assets)
            {
                double weight = (double)(asset.CurrentValue / totalValue);
                (double ret, double vol) = GetAssetAssumptions(asset.Type);
                
                weightedReturn += weight * ret;
                // Simplificación: Asume correlación 1 (escenario conservador de riesgo)
                weightedVol += weight * vol; 
            }

            // Ajuste por diversificación (heurística simple)
            // Si hay > 3 tipos de activos, reducimos volatilidad un 15% por efecto diversificación
            if (assets.Select(a => a.Type).Distinct().Count() >= 3)
            {
                weightedVol *= 0.85;
            }

            double sharpe = weightedVol > 0 ? (weightedReturn - riskFreeRate) / weightedVol : 0;

            return new SharpeRatioResult
            {
                Ratio = sharpe,
                PortfolioReturn = weightedReturn,
                PortfolioRisk = weightedVol,
                RiskFreeRate = riskFreeRate,
                Rating = sharpe > 1.0 ? "Excellent" : sharpe > 0.5 ? "Good" : "Poor"
            };
        }

        private MonteCarloResult RunMonteCarloSimulation(List<PortfolioAsset> assets, decimal initialValue)
        {
            int years = 10;
            int simulations = 500;
            var result = new MonteCarloResult { Years = years, Simulations = simulations };
            
            // Obtener perfil del portafolio
            var sharpe = CalculateSharpeRatio(assets);
            double mu = sharpe.PortfolioReturn;
            double sigma = sharpe.PortfolioRisk;
            double startValue = (double)initialValue;

            var finalValues = new List<double>();
            var rand = new Random();

            // Simulación Geométrica Browniana
            for (int i = 0; i < simulations; i++)
            {
                double currentValue = startValue;
                for (int t = 0; t < years; t++)
                {
                    // Drift + Shock
                    double shock = (rand.NextDouble() * 2.0 - 1.0) + (rand.NextDouble() * 2.0 - 1.0) + (rand.NextDouble() * 2.0 - 1.0); // Aprox Normal
                    shock = shock / 3.0; // Normalizar un poco
                    
                    double ret = mu - (0.5 * sigma * sigma) + (sigma * shock);
                    currentValue *= Math.Exp(ret);
                }
                finalValues.Add(currentValue);
            }

            finalValues.Sort();
            result.Percentile10.Add(finalValues[(int)(simulations * 0.1)]); // Pessimistic
            result.Percentile50.Add(finalValues[(int)(simulations * 0.5)]); // Expected
            result.Percentile90.Add(finalValues[(int)(simulations * 0.9)]); // Optimistic
            
            result.ExpectedReturn = mu;
            result.Volatility = sigma;

            return result;
        }

        private (double ret, double vol) GetAssetAssumptions(AssetType type) => type switch
        {
            AssetType.Stock => (0.08, 0.15),
            AssetType.ETF => (0.07, 0.12),
            AssetType.Bond => (0.04, 0.05),
            AssetType.Crypto => (0.15, 0.60),
            AssetType.Cash => (0.02, 0.01),
            AssetType.RealEstate => (0.06, 0.08),
            _ => (0.05, 0.10)
        };
    }
}