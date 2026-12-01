using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanzasPersonal.ViewModels
{
    public partial class EducationalTooltipViewModel : BaseViewModel
    {
        [ObservableProperty]
        private string _metricName = string.Empty;

        [ObservableProperty]
        private string _currentValue = string.Empty;

        [ObservableProperty]
        private string _idealRange = string.Empty;

        [ObservableProperty]
        private string _explanation = string.Empty;

        [ObservableProperty]
        private string _referenceValue = string.Empty;

        [ObservableProperty]
        private TooltipType _tooltipType;

        public void SetTooltip(string metricName, string currentValue, string idealRange, string explanation, string referenceValue, TooltipType type = TooltipType.Info)
        {
            MetricName = metricName;
            CurrentValue = currentValue;
            IdealRange = idealRange;
            Explanation = explanation;
            ReferenceValue = referenceValue;
            TooltipType = type;
        }

        public void SetSavingsRateTooltip(double currentRate)
        {
            MetricName = "Tasa de Ahorro";
            CurrentValue = $"{currentRate:F1}%";
            IdealRange = "20% - 50%+";
            Explanation = "Porcentaje de tus ingresos que ahorras e inviertes cada mes.";
            ReferenceValue = "FIRE: 50%+ | Mínimo saludable: 20%";
            TooltipType = TooltipType.Success;
        }

        public void SetDebtToAssetRatioTooltip(double currentRatio)
        {
            MetricName = "Ratio Deuda/Patrimonio";
            CurrentValue = $"{currentRatio:F1}%";
            IdealRange = "< 40%";
            Explanation = "Porcentaje de tu patrimonio que está comprometido con deudas.";
            ReferenceValue = "Saludable: < 40% | Riesgo: > 60%";
            TooltipType = currentRatio < 40 ? TooltipType.Success : TooltipType.Warning;
        }

        public void SetNetCashFlowTooltip(decimal currentFlow)
        {
            MetricName = "Flujo de Caja Neto";
            CurrentValue = $"{currentFlow:C}";
            IdealRange = "Positivo";
            Explanation = "Diferencia entre tus ingresos y gastos mensuales.";
            ReferenceValue = "Positivo = Ahorro | Negativo = Déficit";
            TooltipType = currentFlow >= 0 ? TooltipType.Success : TooltipType.Error;
        }

        public void SetHealthScoreTooltip(int score)
        {
            MetricName = "Puntaje de Salud Financiera";
            CurrentValue = $"{score}/100";
            IdealRange = "60 - 100";
            Explanation = "Indicador general de tu salud financiera basado en múltiples factores.";
            ReferenceValue = "Excelente: 80+ | Bueno: 60-79 | Atención: <60";
            TooltipType = score >= 60 ? TooltipType.Success : (score >= 40 ? TooltipType.Warning : TooltipType.Error);
        }
    }

    public enum TooltipType
    {
        Info,
        Success,
        Warning,
        Error
    }
}