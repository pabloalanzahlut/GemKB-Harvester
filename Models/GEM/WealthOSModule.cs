namespace FinanzasPersonal.Models.GEM
{
    public enum WealthOSModule
    {
        Module01_Diagnostico = 1,
        Module02_CashFlow = 2,
        Module03_PerfilRiesgo = 3,
        Module04_Habitos = 4,
        Module05_InversionFundamental = 5,
        Module06_VehiculosFIRE = 6,
        Module07_AsignacionActivos = 7,
        Module08_Rebalanceo = 8,
        Module09_Resiliencia = 9,
        Module10_LegalFiscal = 10,
        Module11_SeguimientoKPIs = 11,
        Module12_Legado = 12
    }

    public static class WealthOSModuleExtensions
    {
        public static string GetDisplayName(this WealthOSModule module) => module switch
        {
            WealthOSModule.Module01_Diagnostico => "Módulo 1: Diagnóstico Inicial",
            WealthOSModule.Module02_CashFlow => "Módulo 2: Cash Flow y Automatización",
            WealthOSModule.Module03_PerfilRiesgo => "Módulo 3: Perfil de Riesgo y Psicología",
            WealthOSModule.Module04_Habitos => "Módulo 4: Hábitos y Conductas",
            WealthOSModule.Module05_InversionFundamental => "Módulo 5: Estrategias de Inversión",
            WealthOSModule.Module06_VehiculosFIRE => "Módulo 6: Vehículos FIRE",
            WealthOSModule.Module07_AsignacionActivos => "Módulo 7: Asignación de Activos",
            WealthOSModule.Module08_Rebalanceo => "Módulo 8: Rebalanceo y Monitoreo",
            WealthOSModule.Module09_Resiliencia => "Módulo 9: Resiliencia Financiera",
            WealthOSModule.Module10_LegalFiscal => "Módulo 10: Marco Legal y Fiscal",
            WealthOSModule.Module11_SeguimientoKPIs => "Módulo 11: Seguimiento y KPIs",
            WealthOSModule.Module12_Legado => "Módulo 12: Legado Patrimonial",
            _ => "Módulo Desconocido"
        };

        public static string GetDescription(this WealthOSModule module) => module switch
        {
            WealthOSModule.Module01_Diagnostico => "Análisis de ingresos, gastos, activos, pasivos y ratio deuda/patrimonio",
            WealthOSModule.Module02_CashFlow => "Presupuesto cero-based, eliminación de gastos innecesarios, automatización",
            WealthOSModule.Module03_PerfilRiesgo => "Tolerancia al riesgo, sesgos conductuales, gratificación instantánea",
            WealthOSModule.Module04_Habitos => "Rutinas de millonario, disciplina matutina, eliminación de distracciones",
            WealthOSModule.Module05_InversionFundamental => "DCA, margen de seguridad, interés compuesto, costo de oportunidad",
            WealthOSModule.Module06_VehiculosFIRE => "ETFs, inmuebles, dropshipping, KDP, SaaS, arbitraje",
            WealthOSModule.Module07_AsignacionActivos => "Diversificación global, equilibrio RV/Bonos/Oro, crypto ≤5%",
            WealthOSModule.Module08_Rebalanceo => "Regla ±5%, revisión cuatrimestral, ajuste por ciclo de vida",
            WealthOSModule.Module09_Resiliencia => "Stress testing, fondo emergencia ≥12 meses, Monte Carlo",
            WealthOSModule.Module10_LegalFiscal => "Optimización fiscal, jurisdicción, compliance conceptual",
            WealthOSModule.Module11_SeguimientoKPIs => "Reporte family office, Sharpe Ratio, drawdown, tasa ahorro",
            WealthOSModule.Module12_Legado => "Holding, herencias, seguros, blindaje, plan de salida",
            _ => string.Empty
        };

        public static ExpertRole[] GetPrimaryExperts(this WealthOSModule module) => module switch
        {
            WealthOSModule.Module01_Diagnostico => new[] { ExpertRole.FinancialArchitect, ExpertRole.FinancialExpert },
            WealthOSModule.Module02_CashFlow => new[] { ExpertRole.PersonalFinanceExpert, ExpertRole.FinancialArchitect },
            WealthOSModule.Module03_PerfilRiesgo => new[] { ExpertRole.FinancialExpert, ExpertRole.PersonalFinanceExpert },
            WealthOSModule.Module04_Habitos => new[] { ExpertRole.PersonalFinanceExpert, ExpertRole.FinancialArchitect },
            WealthOSModule.Module05_InversionFundamental => new[] { ExpertRole.FinancialExpert, ExpertRole.FinancialArchitect },
            WealthOSModule.Module06_VehiculosFIRE => new[] { ExpertRole.FinancialArchitect, ExpertRole.TaxExpert },
            WealthOSModule.Module07_AsignacionActivos => new[] { ExpertRole.FinancialExpert, ExpertRole.EconomistExpert },
            WealthOSModule.Module08_Rebalanceo => new[] { ExpertRole.FinancialArchitect, ExpertRole.FinancialExpert },
            WealthOSModule.Module09_Resiliencia => new[] { ExpertRole.FinancialExpert, ExpertRole.EconomistExpert },
            WealthOSModule.Module10_LegalFiscal => new[] { ExpertRole.TaxExpert, ExpertRole.FinancialArchitect },
            WealthOSModule.Module11_SeguimientoKPIs => new[] { ExpertRole.FinancialArchitect, ExpertRole.FinancialExpert },
            WealthOSModule.Module12_Legado => new[] { ExpertRole.TaxExpert, ExpertRole.FinancialArchitect },
            _ => Array.Empty<ExpertRole>()
        };
    }
}
