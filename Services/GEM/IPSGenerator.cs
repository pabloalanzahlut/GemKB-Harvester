using System.Text;
using System.Text.RegularExpressions;
using FinanzasPersonal.Models.GEM;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace FinanzasPersonal.Services.GEM
{
    public class IPSGenerator : IIPSGenerator
    {
        public IPSDocument GenerateIPS(UserFinancialData data)
        {
            var ips = new IPSDocument
            {
                CreatedDate = DateTime.Now,
                Version = "1.0",
                Certifications = new List<string>
                {
                    "CFP_Standards",
                    "CFA_Investment_Foundations",
                    "ISO_22222",
                    "Behavioral_Finance"
                }
            };

            ips.Objectives = GenerateObjectives(data);
            ips.RiskParameters = GenerateRiskParameters(data);
            ips.AllocationPolicy = GenerateAllocationPolicy(data);
            ips.Guidelines = GenerateGuidelines(data);
            ips.TaxStrategy = GenerateTaxStrategy(data);
            ips.Monitoring = GenerateMonitoring(data);

            return ips;
        }

        private InvestmentObjectives GenerateObjectives(UserFinancialData data)
        {
            var firENumber = data.NetWorth > 0 
                ? (data.MonthlySavings > 0 ? (data.NetWorth * 25) / data.MonthlySavings * 12 : 0)
                : 0;

            return new InvestmentObjectives
            {
                PrimaryGoal = "Alcanzar independencia financiera y libertad de tiempo",
                SecondaryGoals = "Generar ingresos pasivos suficientes para cubrir gastos básicos",
                TargetReturn = 0.07m,
                TimeHorizonYears = data.InvestmentHorizonYears,
                RequiredMonthlyContribution = data.MonthlySavings,
                TargetPortfolioValue = data.NetWorth * 25
            };
        }

        private RiskParameters GenerateRiskParameters(UserFinancialData data)
        {
            return new RiskParameters
            {
                RiskTolerance = data.RiskTolerance,
                MaxDrawdown = 0.20m,
                MaxVolatility = 0.15m,
                RiskConstraints = new List<string>
                {
                    "Sin apalancamiento",
                    "Crypto máximo 5% del portfolio",
                    "Sin derivados especulativos"
                },
                StressTests = new StressTestResults
                {
                    BaseCaseReturn = 0.07m,
                    AdverseCaseReturn = -0.15m,
                    CatastrophicCaseReturn = -0.30m,
                    ProbabilityBase = 0.60m,
                    ProbabilityAdverse = 0.30m,
                    ProbabilityCatastrophic = 0.10m
                }
            };
        }

        private AssetAllocationPolicy GenerateAllocationPolicy(UserFinancialData data)
        {
            var equityPercent = data.RiskTolerance switch
            {
                >= 8 => 80,
                >= 6 => 70,
                >= 4 => 60,
                >= 2 => 50,
                _ => 40
            };

            var bondsPercent = 100 - equityPercent;

            return new AssetAllocationPolicy
            {
                Targets = new TargetAllocation
                {
                    DomesticStocks = equityPercent * 0.4m,
                    InternationalStocks = equityPercent * 0.4m,
                    EmergingMarkets = equityPercent * 0.2m,
                    BondsGovernment = bondsPercent * 0.6m,
                    BondsCorporate = bondsPercent * 0.4m,
                    RealEstate = 5,
                    Commodities = 2,
                    CashEquivalents = 5
                },
                AllowableDeviations = new[] { -5m, 5m },
                ApprovedAssets = new List<string>
                {
                    "ETFs indexados (VWCE, IWDA, SPY)",
                    "Fondos de bonos de gobierno",
                    "Inmuebles de alquiler",
                    "Oro físico"
                },
                ProhibitedAssets = new List<string>
                {
                    "Criptomonedas especulativas (>5%)",
                    "Derivados de apalancamiento",
                    "Acciones de empresas no analizadas"
                },
                MinCashPercent = 3,
                MaxCryptoPercent = 5
            };
        }

        private InvestmentGuidelines GenerateGuidelines(UserFinancialData data)
        {
            return new InvestmentGuidelines
            {
                Strategy = "Indexado pasivo con rebalanceo cuatrimestral",
                Principles = new List<string>
                {
                    "DCA mensual independiente del mercado",
                    "Margen de seguridad del 30% para decisiones",
                    "Costos totales < 0.30% anual",
                    "No vender en caídas > 20% sin reason fundamental"
                },
                RebalancingFrequency = "Cuatrimestral (cada 4 meses)",
                MinTradeAmount = 500,
                LiquidityRequirements = new List<string>
                {
                    "Efectivo >= 3 meses gastos",
                    "Fondo emergencia >= 12 meses",
                    "Liquidez < 7 días para necesidades"
                }
            };
        }

        private TaxStrategy GenerateTaxStrategy(UserFinancialData data)
        {
            return new TaxStrategy
            {
                Jurisdiction = "España (Residente Fiscal)",
                OptimizationStrategies = new List<string>
                {
                    "Aprovéchate de deducciones por inversión en vivienda habitual",
                    "Utiliza planes de pensiones para reducción fiscal",
                    "Considera cuentas de brokerage para flexibilidad",
                    "Espera 1 año para tributar como ganancias de capital a largo plazo"
                },
                TaxLotMethod = "FIFO para simplificar",
                TaxDeferredAccounts = new List<string>
                {
                    "Plan de Pensiones Individual",
                    "PIAS (Plan Individual de Ahorro Sistemático)"
                }
            };
        }

        private MonitoringRebalancing GenerateMonitoring(UserFinancialData data)
        {
            return new MonitoringRebalancing
            {
                ReviewFrequency = "Cuatrimestral",
                KPIs = new List<string>
                {
                    "Tasa de ahorro mensual",
                    "Ratio deuda/patrimonio",
                    "Ingresos pasivos / Gastos totales",
                    "Drawdown máximo desde peak"
                },
                TargetSharpeRatio = 0.8m,
                TargetSortinoRatio = 1.0m,
                PerformanceBenchmark = "VWCE (Vanguard World Stock Index)"
            };
        }

        public string GenerateIPSYaml(IPSDocument ips)
        {
            var yaml = new StringBuilder();
            yaml.AppendLine("# ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("# INVESTMENT POLICY STATEMENT (IPS) - GEM C.A.P. ÉLITE");
            yaml.AppendLine("# ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine($"# Versión: {ips.Version}");
            yaml.AppendLine($"# Fecha: {ips.CreatedDate:yyyy-MM-dd}");
            yaml.AppendLine($"# Certificaciones: {string.Join(", ", ips.Certifications)}");
            yaml.AppendLine();
            
            yaml.AppendLine("investment_policy_statement:");
            yaml.AppendLine("  version: \"" + ips.Version + "\"");
            yaml.AppendLine("  created_date: \"" + ips.CreatedDate:yyyy-MM-dd + "\"");
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 1. OBJETIVOS DE INVERSIÓN");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  objectives:");
            yaml.AppendLine($"    primary_goal: \"{ips.Objectives.PrimaryGoal}\"");
            yaml.AppendLine($"    secondary_goals: \"{ips.Objectives.SecondaryGoals}\"");
            yaml.AppendLine($"    target_return: {ips.Objectives.TargetReturn:P1}");
            yaml.AppendLine($"    time_horizon_years: {ips.Objectives.TimeHorizonYears}");
            yaml.AppendLine($"    required_monthly_contribution: {ips.Objectives.RequiredMonthlyContribution:C}");
            yaml.AppendLine($"    target_portfolio_value: {ips.Objectives.TargetPortfolioValue:C}");
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 2. PARÁMETROS DE RIESGO");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  risk_parameters:");
            yaml.AppendLine($"    risk_tolerance: {ips.RiskParameters.RiskTolerance}/10");
            yaml.AppendLine($"    max_drawdown: {ips.RiskParameters.MaxDrawdown:P0}");
            yaml.AppendLine($"    max_volatility: {ips.RiskParameters.MaxVolatility:P0}");
            yaml.AppendLine("    constraints:");
            foreach (var constraint in ips.RiskParameters.RiskConstraints)
            {
                yaml.AppendLine($"      - \"{constraint}\"");
            }
            yaml.AppendLine("    stress_tests:");
            yaml.AppendLine($"      base_case_return: {ips.RiskParameters.StressTests.BaseCaseReturn:P0}");
            yaml.AppendLine($"      adverse_case_return: {ips.RiskParameters.StressTests.AdverseCaseReturn:P0}");
            yaml.AppendLine($"      catastrophic_case_return: {ips.RiskParameters.StressTests.CatastrophicCaseReturn:P0}");
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 3. POLÍTICA DE ASIGNACIÓN DE ACTIVOS");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  asset_allocation_policy:");
            yaml.AppendLine("    targets:");
            yaml.AppendLine($"      domestic_stocks: {ips.AllocationPolicy.Targets.DomesticStocks:P1}");
            yaml.AppendLine($"      international_stocks: {ips.AllocationPolicy.Targets.InternationalStocks:P1}");
            yaml.AppendLine($"      emerging_markets: {ips.AllocationPolicy.Targets.EmergingMarkets:P1}");
            yaml.AppendLine($"      government_bonds: {ips.AllocationPolicy.Targets.BondsGovernment:P1}");
            yaml.AppendLine($"      corporate_bonds: {ips.AllocationPolicy.Targets.BondsCorporate:P1}");
            yaml.AppendLine($"      real_estate: {ips.AllocationPolicy.Targets.RealEstate:P1}");
            yaml.AppendLine($"      commodities: {ips.AllocationPolicy.Targets.Commodities:P1}");
            yaml.AppendLine($"      cash_equivalents: {ips.AllocationPolicy.Targets.CashEquivalents:P1}");
            yaml.AppendLine("    allowable_deviations: [\"±5%\"]");
            yaml.AppendLine("    approved_assets:");
            foreach (var asset in ips.AllocationPolicy.ApprovedAssets)
            {
                yaml.AppendLine($"      - \"{asset}\"");
            }
            yaml.AppendLine("    prohibited_assets:");
            foreach (var asset in ips.AllocationPolicy.ProhibitedAssets)
            {
                yaml.AppendLine($"      - \"{asset}\"");
            }
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 4. GUÍAS DE INVERSIÓN");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  investment_guidelines:");
            yaml.AppendLine($"    strategy: \"{ips.Guidelines.Strategy}\"");
            yaml.AppendLine("    principles:");
            foreach (var principle in ips.Guidelines.Principles)
            {
                yaml.AppendLine($"      - \"{principle}\"");
            }
            yaml.AppendLine($"    rebalancing_frequency: \"{ips.Guidelines.RebalancingFrequency}\"");
            yaml.AppendLine($"    min_trade_amount: {ips.Guidelines.MinTradeAmount:C}");
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 5. ESTRATEGIA FISCAL");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  tax_strategy:");
            yaml.AppendLine($"    jurisdiction: \"{ips.TaxStrategy.Jurisdiction}\"");
            yaml.AppendLine("    optimization_strategies:");
            foreach (var strategy in ips.TaxStrategy.OptimizationStrategies)
            {
                yaml.AppendLine($"      - \"{strategy}\"");
            }
            yaml.AppendLine($"    tax_lot_method: \"{ips.TaxStrategy.TaxLotMethod}\"");
            yaml.AppendLine();
            
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  # 6. MONITOREO Y REBALANCEO");
            yaml.AppendLine("  # ═══════════════════════════════════════════════════════════════");
            yaml.AppendLine("  monitoring:");
            yaml.AppendLine($"    review_frequency: \"{ips.Monitoring.ReviewFrequency}\"");
            yaml.AppendLine("    kpis:");
            foreach (var kpi in ips.Monitoring.KPIs)
            {
                yaml.AppendLine($"      - \"{kpi}\"");
            }
            yaml.AppendLine($"    target_sharpe_ratio: {ips.Monitoring.TargetSharpeRatio}");
            yaml.AppendLine($"    performance_benchmark: \"{ips.Monitoring.PerformanceBenchmark}\"");

            return yaml.ToString();
        }

        public void SaveIPS(IPSDocument ips, string filePath)
        {
            var yaml = GenerateIPSYaml(ips);
            File.WriteAllText(filePath, yaml);
        }

        public IPSDocument LoadIPS(string filePath)
        {
            var yaml = File.ReadAllText(filePath);
            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(UnderscoredNamingConvention.Instance)
                .Build();
            
            var yamlObj = deserializer.Deserialize<Dictionary<string, object>>(yaml);
            
            var ips = new IPSDocument();
            if (yamlObj.TryGetValue("investment_policy_statement", out var ipsObj))
            {
                // Parse loaded IPS data
                // Implementation would deserialize the YAML back to IPSDocument
            }
            
            return ips;
        }

        public void ValidateIPS(IPSDocument ips, out List<string> errors, out List<string> warnings)
        {
            errors = new List<string>();
            warnings = new List<string>();

            if (ips.Objectives.TargetReturn > 0.15m)
                warnings.Add("Objetivo de retorno del 15%+ es agresivo. Considera reducir.");
            
            if (ips.AllocationPolicy.Targets.CryptoPercent > 0.05m)
                errors.Add("Crypto excede el máximo recomendado de 5%.");
            
            if (ips.AllocationPolicy.Targets.Total != 1.0m)
                errors.Add("La asignación de activos no suma 100%.");
            
            if (ips.RiskParameters.RiskTolerance > 10 || ips.RiskParameters.RiskTolerance < 1)
                errors.Add("La tolerancia al riesgo debe estar entre 1 y 10.");
        }
    }
}
