using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanzasPersonal.ViewModels
{
    public partial class EmptyStateViewModel : BaseViewModel
    {
        [ObservableProperty]
        private EmptyStateType _stateType;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _message = string.Empty;

        [ObservableProperty]
        private string _actionLabel = string.Empty;

        [ObservableProperty]
        private string _icon = "⚠";

        public EmptyStateViewModel()
        {
        }

        public void SetState(EmptyStateType type)
        {
            StateType = type;
            switch (type)
            {
                case EmptyStateType.NoTransactions:
                    Title = "Sin datos registrados";
                    Message = "↓ + Nueva Transacción o Importar CSV";
                    ActionLabel = "Agregar Transacción";
                    Icon = "📊";
                    break;
                case EmptyStateType.NoChartData:
                    Title = "Sin datos para gráfico";
                    Message = "↑ Carga tus transacciones para ver distribución";
                    ActionLabel = "Importar CSV";
                    Icon = "📈";
                break;
                case EmptyStateType.NoGoals:
                    Title = "Sin metas definidas";
                    Message = "Configura tus objetivos financieros";
                    ActionLabel = "Crear Meta";
                    Icon = "🎯";
                    break;
                case EmptyStateType.NoBackups:
                    Title = "Sin respaldos";
                    Message = "Aún no se han creado respaldos";
                    ActionLabel = "Crear Respaldo";
                    Icon = "💾";
                    break;
                case EmptyStateType.ImportError:
                    Title = "Error en importación";
                    Message = "Verifica el formato del archivo";
                    ActionLabel = "Reintentar";
                    Icon = "❌";
                    break;
                default:
                    Title = "Sin datos";
                    Message = "Agrega información para continuar";
                    ActionLabel = "Agregar";
                    Icon = "📋";
                    break;
            }
        }
    }

    public enum EmptyStateType
    {
        NoTransactions,
        NoChartData,
        NoGoals,
        NoBackups,
        ImportError,
        Generic
    }
}