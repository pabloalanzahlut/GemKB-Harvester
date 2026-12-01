using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public partial class VisualCounterViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _icon = "📊";

        [ObservableProperty]
        private string _label = "Contador";

        [ObservableProperty]
        private string _value = "0";

        [ObservableProperty]
        private string _unit = "";

        [ObservableProperty]
        private string _subtext = "";

        [ObservableProperty]
        private Brush _valueColor = Brushes.White;

        [ObservableProperty]
        private Visibility _subtextVisibility = Visibility.Collapsed;

        public VisualCounterViewModel()
        {
        }

        public VisualCounterViewModel(string icon, string label, string value, string unit = "", string subtext = "")
        {
            Icon = icon;
            Label = label;
            Value = value;
            Unit = unit;
            Subtext = subtext;
            SubtextVisibility = string.IsNullOrEmpty(subtext) ? Visibility.Collapsed : Visibility.Visible;
        }

        partial void OnSubtextChanged(string value)
        {
            SubtextVisibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}