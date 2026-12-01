namespace FinanzasPersonal.Models.GEM
{
    public enum ExpertRole
    {
        FinancialArchitect,
        TaxExpert,
        FinancialExpert,
        EconomistExpert,
        PersonalFinanceExpert
    }

    public static class ExpertRoleExtensions
    {
        public static string GetDisplayName(this ExpertRole role) => role switch
        {
            ExpertRole.FinancialArchitect => "Arquitecto Financiero FIRE",
            ExpertRole.TaxExpert => "Contador Experto",
            ExpertRole.FinancialExpert => "Financista Experto",
            ExpertRole.EconomistExpert => "Economista Experto",
            ExpertRole.PersonalFinanceExpert => "Experto en Finanzas Personales",
            _ => "Experto Desconocido"
        };

        public static string GetSpecialization(this ExpertRole role) => role switch
        {
            ExpertRole.FinancialArchitect => "Guardián de la Disciplina FIRE",
            ExpertRole.TaxExpert => "Optimización Fiscal",
            ExpertRole.FinancialExpert => "Valoración y Riesgo",
            ExpertRole.EconomistExpert => "Análisis Macroeconómico",
            ExpertRole.PersonalFinanceExpert => "Psicología y Hábitos Financieros",
            _ => string.Empty
        };

        public static string[] GetKeyPrinciples(this ExpertRole role) => role switch
        {
            ExpertRole.FinancialArchitect => new[] { "Margen de seguridad", "Interés compuesto", "Disciplina estricta" },
            ExpertRole.TaxExpert => new[] { "Optimización legal", "Compliance fiscal", "Estructuración" },
            ExpertRole.FinancialExpert => new[] { "Valoración rigurosa", "Gestión de riesgo", "Análisis fundamental" },
            ExpertRole.EconomistExpert => new[] { "Análisis macro", "Política monetaria", "Ciclos económicos" },
            ExpertRole.PersonalFinanceExpert => new[] { "Psicología del dinero", "Hábitos millonarios", "Coaching conductual" },
            _ => Array.Empty<string>()
        };
    }
}
