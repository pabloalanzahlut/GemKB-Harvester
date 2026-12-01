using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace FinanzasPersonal.Views.Components
{
    public partial class ModuleProgressIndicator : ObservableObject
    {
        [ObservableProperty]
        private SolidColorBrush _module1Color = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10b981"));

        [ObservableProperty]
        private string _module1Status = "● Completo";

        [ObservableProperty]
        private SolidColorBrush _module2Color = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#f59e0b"));

        [ObservableProperty]
        private string _module2Status = "⏳ En Progreso";

        [ObservableProperty]
        private SolidColorBrush _module3Color = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6b7280"));

        [ObservableProperty]
        private string _module3Status = "● Pendiente";

        public ICommand RunDiagnosticsCommand { get; }

        public ModuleProgressIndicator()
        {
            RunDiagnosticsCommand = new RelayCommand(ExecuteRunDiagnostics);
        }

        private void ExecuteRunDiagnostics()
        {
            Module1Color = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10b981"));
            Module1Status = "● Completo";
            Module2Color = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#10b981"));
            Module2Status = "● Completo";
        }
    }
}
