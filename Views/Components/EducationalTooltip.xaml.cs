using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace FinanzasPersonal.Views.Components
{
    public partial class EducationalTooltip : UserControl
    {
        public static readonly DependencyProperty MetricNameProperty =
            DependencyProperty.Register(nameof(MetricName), typeof(string), typeof(EducationalTooltip));

        public string MetricName
        {
            get => (string)GetValue(MetricNameProperty);
            set => SetValue(MetricNameProperty, value);
        }

        public static readonly DependencyProperty CurrentValueProperty =
            DependencyProperty.Register(nameof(CurrentValue), typeof(string), typeof(EducationalTooltip));

        public string CurrentValue
        {
            get => (string)GetValue(CurrentValueProperty);
            set => SetValue(CurrentValueProperty, value);
        }

        public static readonly DependencyProperty IdealRangeProperty =
            DependencyProperty.Register(nameof(IdealRange), typeof(string), typeof(EducationalTooltip));

        public string IdealRange
        {
            get => (string)GetValue(IdealRangeProperty);
            set => SetValue(IdealRangeProperty, value);
        }

        public static readonly DependencyProperty ExplanationProperty =
            DependencyProperty.Register(nameof(Explanation), typeof(string), typeof(EducationalTooltip));

        public string Explanation
        {
            get => (string)GetValue(ExplanationProperty);
            set => SetValue(ExplanationProperty, value);
        }

        public static readonly DependencyProperty ReferenceValueProperty =
            DependencyProperty.Register(nameof(ReferenceValue), typeof(string), typeof(EducationalTooltip));

        public string ReferenceValue
        {
            get => (string)GetValue(ReferenceValueProperty);
            set => SetValue(ReferenceValueProperty, value);
        }

        public static readonly DependencyProperty TooltipTypeProperty =
            DependencyProperty.Register(nameof(TooltipType), typeof(ViewModels.TooltipType), typeof(EducationalTooltip),
                new PropertyMetadata(ViewModels.TooltipType.Info, OnTooltipTypeChanged));

        public ViewModels.TooltipType TooltipType
        {
            get => (ViewModels.TooltipType)GetValue(TooltipTypeProperty);
            set => SetValue(TooltipTypeProperty, value);
        }

        public static readonly DependencyProperty IsOpenProperty =
            DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(EducationalTooltip));

        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            set => SetValue(IsOpenProperty, value);
        }

        public EducationalTooltip()
        {
            InitializeComponent();
            DataContext = new ViewModels.EducationalTooltipViewModel();
        }

        private static void OnTooltipTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is EducationalTooltip control && e.NewValue is ViewModels.TooltipType type)
            {
                var color = type switch
                {
                    ViewModels.TooltipType.Success => "#10b981",
                    ViewModels.TooltipType.Warning => "#f59e0b",
                    ViewModels.TooltipType.Error => "#ef4444",
                    _ => "#6366f1"
                };
                control.BorderBrush = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
            }
        }

        public void ShowSavingsRateTip(double rate)
        {
            if (DataContext is ViewModels.EducationalTooltipViewModel vm)
            {
                vm.SetSavingsRateTooltip(rate);
                MetricName = vm.MetricName;
                CurrentValue = vm.CurrentValue;
                IdealRange = vm.IdealRange;
                Explanation = vm.Explanation;
                ReferenceValue = vm.ReferenceValue;
                TooltipType = vm.TooltipType;
                IsOpen = true;
            }
        }

        public void ShowDebtToAssetRatioTip(double ratio)
        {
            if (DataContext is ViewModels.EducationalTooltipViewModel vm)
            {
                vm.SetDebtToAssetRatioTooltip(ratio);
                MetricName = vm.MetricName;
                CurrentValue = vm.CurrentValue;
                IdealRange = vm.IdealRange;
                Explanation = vm.Explanation;
                ReferenceValue = vm.ReferenceValue;
                TooltipType = vm.TooltipType;
                IsOpen = true;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            IsOpen = false;
        }
    }
}