using System.Text;
using FinanzasPersonal.Models.GEM;

namespace FinanzasPersonal.Services.GEM
{
    public class OnePagePlanGenerator : IOnePagePlanGenerator
    {
        public OnePagePlan GenerateOnePagePlan(UserFinancialData data, IPSDocument? ips = null)
        {
            var plan = new OnePagePlan
            {
                CreatedDate = DateTime.Now,
                ExecutiveSummary = GenerateExecutiveSummary(data),
                Snapshot = GenerateSnapshot(data),
                Goals = GenerateGoalsSummary(data),
                Strategy = GenerateStrategySummary(data, ips),
                WeeklyActions = GenerateActionPlan(data),
                Risks = GenerateRiskSummary(data),
                NextReview = GenerateNextReview()
            };

            return plan;
        }

        private string GenerateExecutiveSummary(UserFinancialData data)
        {
            return $"Plan financiero personalizado para alcanzar independencia financiera. " +
                   $"Con un patrimonio neto de {data.NetWorth:C}, una tasa de ahorro del {data.SavingsRate:P0} " +
                   $"y un flujo de caja mensual de {data.MonthlySavings:C}, el plan se centra en maximizar " +
                   $"la automatización del ahorro, diversificar inversiones y desarrollar hábitos financieros sólidos.";
        }

        private FinancialSnapshot GenerateSnapshot(UserFinancialData data)
        {
            return new FinancialSnapshot
            {
                NetWorth = data.NetWorth,
                MonthlyIncome = data.MonthlyIncome,
                MonthlyExpenses = data.MonthlyExpenses,
                MonthlySavings = data.MonthlySavings,
                SavingsRate = data.SavingsRate,
                PassiveIncome = data.PassiveIncomeMonthly,
                DebtToIncome = data.DebtToEquityRatio
            };
        }

        private GoalsSummary GenerateGoalsSummary(UserFinancialData data)
        {
            var firENumber = data.NetWorth > 0 && data.MonthlySavings > 0 
                ? (data.NetWorth * 25) / data.MonthlySavings * 12 
                : 0;

            var yearsToFIRE = data.MonthlySavings > 0 
                ? Math.Ceiling((data.NetWorth * 25 - data.NetWorth) / (data.MonthlySavings * 12))
                : 0;

            return new GoalsSummary
            {
                ShortTerm = "Establecer fondo de emergencia de 12 meses",
                MediumTerm = $"Alcanzar patrimonio neto de {data.NetWorth * 2:C}",
                LongTerm = $"Alcanzar FIRE number ({firENumber:C}) en {yearsToFIRE} años",
                FIRENumber = $"{firENumber:C}",
                YearsToFIRE = $"{yearsToFIRE} años"
            };
        }

        private StrategySummary GenerateStrategySummary(UserFinancialData data, IPSDocument? ips)
        {
            var equityPercent = data.RiskTolerance >= 6 ? 70 : 60;
            var bondsPercent = 30;

            return new StrategySummary
            {
                Allocation = $"RV: {equityPercent}% / RF: {bondsPercent}% / Oro: 5% / Efectivo: 5%",
                DCAFrequency = "Mensual, día 1 de cada mes",
                Vehicles = "ETF Indexados (VWCE, IWDA), Bonos gobierno, Oro físico",
                RebalancingRule = "Cuatrimestral, regla ±5%"
            };
        }

        private ActionPlan GenerateActionPlan(UserFinancialData data)
        {
            return new ActionPlan
            {
                ThisWeek = new List<string>
                {
                    "Revisar suscripciones y cancelar duplicates",
                    "Configurar transferencia automática de ahorro",
                    "Revisar últimos 3 meses de gastos"
                },
                ThisMonth = new List<string>
                {
                    "Crear/spreadsheet de seguimiento mensual",
                    "Abrir cuenta de broker si no existe",
                    "Establecer primer DCA mensual",
                    "Revisar seguro de salud y vida"
                },
                ThisQuarter = new List<string>
                {
                    "Completar los 12 módulos del Wealth OS",
                    "Generar IPS completo",
                    "Rebalancear portfolio si hay desviación >5%",
                    "Revisar objetivos y ajustar si necesario"
                }
            };
        }

        private RiskSummary GenerateRiskSummary(UserFinancialData data)
        {
            var overallRisk = data.RiskTolerance >= 6 ? "Moderado-Alto" : "Moderado";
            var emergencyFundStatus = data.EmergencyFundMonths >= 12 
                ? "✓ Cubierto (12+ meses)" 
                : $"⚠ Parcial ({data.EmergencyFundMonths} meses)";

            return new RiskSummary
            {
                OverallRisk = overallRisk,
                MainRisks = "Desempleo prolongado, corrección mercado >20%, inflación",
                MitigationStrategy = "Fondo emergencia 12 meses, diversificación, ingresos pasivos",
                EmergencyFundStatus = emergencyFundStatus
            };
        }

        private NextReview GenerateNextReview()
        {
            var nextMonth = DateTime.Now.AddMonths(1);
            return new NextReview
            {
                Date = new DateTime(nextMonth.Year, nextMonth.Month, 1),
                AgendaItems = new List<string>
                {
                    "Verificar ejecución del plan de acción semanal",
                    "Revisar transacciones del mes",
                    "Actualizar progreso en módulos Wealth OS",
                    "Evaluar ajustes necesarios"
                }
            };
        }

        public string GenerateOnePagePlanMarkdown(OnePagePlan plan)
        {
            var md = new StringBuilder();
            md.AppendLine("# ═══════════════════════════════════════════════════════════════");
            md.AppendLine("# ONE-PAGE PLAN FINANCIERO - GEM C.A.P. ÉLITE");
            md.AppendLine("# ═══════════════════════════════════════════════════════════════");
            md.AppendLine($"**Fecha:** {plan.CreatedDate:yyyy-MM-dd}");
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## 📊 RESUMEN EJECUTIVO");
            md.AppendLine("---");
            md.AppendLine(plan.ExecutiveSummary);
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## 💰 SNAPSHOT FINANCIERO");
            md.AppendLine("---");
            md.AppendLine("| Métrica | Valor |");
            md.AppendLine("|---------|-------|");
            md.AppendLine($"| Patrimonio Neto | {plan.Snapshot.NetWorth:C} |");
            md.AppendLine($"| Ingresos Mensuales | {plan.Snapshot.MonthlyIncome:C} |");
            md.AppendLine($"| Gastos Mensuales | {plan.Snapshot.MonthlyExpenses:C} |");
            md.AppendLine($"| Ahorro Mensual | {plan.Snapshot.MonthlySavings:C} |");
            md.AppendLine($"| Tasa de Ahorro | {plan.Snapshot.SavingsRate:P0} |");
            md.AppendLine($"| Ingresos Pasivos | {plan.Snapshot.PassiveIncome:C} |");
            md.AppendLine($"| Ratio Deuda/Patrimonio | {plan.Snapshot.DebtToIncome:P1} |");
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## 🎯 METAS");
            md.AppendLine("---");
            md.AppendLine($"| Horizonte | Meta |");
            md.AppendLine("|-----------|------|");
            md.AppendLine($"| Corto Plazo | {plan.Goals.ShortTerm} |");
            md.AppendLine($"| Mediano Plazo | {plan.Goals.MediumTerm} |");
            md.AppendLine($"| Largo Plazo | {plan.Goals.LongTerm} |");
            md.AppendLine($"| **FIRE Number** | {plan.Goals.FIRENumber} |");
            md.AppendLine($"| **Años para FIRE** | {plan.Goals.YearsToFIRE} |");
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## 📈 ESTRATEGIA");
            md.AppendLine("---");
            md.AppendLine($"| Componente | Detalle |");
            md.AppendLine("|------------|---------|");
            md.AppendLine($"| Asignación | {plan.Strategy.Allocation} |");
            md.AppendLine($"| DCA | {plan.Strategy.DCAFrequency} |");
            md.AppendLine($"| Vehículos | {plan.Strategy.Vehicles} |");
            md.AppendLine($"| Rebalanceo | {plan.Strategy.RebalancingRule} |");
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## ✅ PLAN DE ACCIÓN");
            md.AppendLine("---");
            md.AppendLine("### Esta Semana");
            foreach (var action in plan.WeeklyActions.ThisWeek)
            {
                md.AppendLine($"- [ ] {action}");
            }
            md.AppendLine();
            md.AppendLine("### Este Mes");
            foreach (var action in plan.WeeklyActions.ThisMonth)
            {
                md.AppendLine($"- [ ] {action}");
            }
            md.AppendLine();
            md.AppendLine("### Este Trimestre");
            foreach (var action in plan.WeeklyActions.ThisQuarter)
            {
                md.AppendLine($"- [ ] {action}");
            }
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## ⚠️ RIESGOS");
            md.AppendLine("---");
            md.AppendLine($"| Aspecto | Evaluación |");
            md.AppendLine("|---------|------------|");
            md.AppendLine($"| Riesgo General | {plan.Risks.OverallRisk} |");
            md.AppendLine($"| Principales Riesgos | {plan.Risks.MainRisks} |");
            md.AppendLine($"| Mitigación | {plan.Risks.MitigationStrategy} |");
            md.AppendLine($"| Fondo Emergencia | {plan.Risks.EmergencyFundStatus} |");
            md.AppendLine();
            
            md.AppendLine("---");
            md.AppendLine("## 📅 PRÓXIMA REVISIÓN");
            md.AppendLine("---");
            md.AppendLine($"**Fecha:** {plan.NextReview.Date:yyyy-MM-dd}");
            md.AppendLine();
            md.AppendLine("**Agenda:**");
            foreach (var item in plan.NextReview.AgendaItems)
            {
                md.AppendLine($"- {item}");
            }
            md.AppendLine();
            md.AppendLine("---");
            md.AppendLine("*GEM C.A.P. Élite - Tu Consejo de Administración Personal*");

            return md.ToString();
        }

        public void SaveOnePagePlan(OnePagePlan plan, string filePath)
        {
            var markdown = GenerateOnePagePlanMarkdown(plan);
            File.WriteAllText(filePath, markdown);
        }

        public OnePagePlan LoadOnePagePlan(string filePath)
        {
            var markdown = File.ReadAllText(filePath);
            // Parse markdown back to OnePagePlan object
            // Simplified implementation - would need proper markdown parsing
            return new OnePagePlan();
        }
    }
}
