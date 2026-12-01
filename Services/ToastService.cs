using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace FinanzasPersonal.Services
{
    public static class ToastService
    {
        private static Panel? _container;

        public static void Initialize(Panel container)
        {
            _container = container;
        }

        public static void ShowSuccess(string message) => Show(message, "SuccessNotification");
        public static void ShowError(string message) => Show(message, "ErrorNotification");
        public static void ShowInfo(string message) => Show(message, "SuccessNotification"); // Default to success or create info style
        public static void ShowWarning(string message) => Show(message, "WarningNotification"); // Use warning style

        private static void Show(string message, string styleKey)
        {
            if (_container == null) return;

            _container.Dispatcher.Invoke(() =>
            {
                var style = _container.TryFindResource(styleKey) as Style;
                var border = new Border
                {
                    Style = style,
                    Background = style == null ? (styleKey.Contains("Error") ? Brushes.Red : Brushes.Green) : null,
                    Padding = style == null ? new Thickness(10) : default(Thickness),
                    Margin = style == null ? new Thickness(5) : default(Thickness),
                    Child = new TextBlock
                    {
                        Text = message,
                        Foreground = Brushes.White,
                        TextWrapping = TextWrapping.Wrap,
                        FontWeight = FontWeights.SemiBold
                    }
                };

                if (style == null)
                {
                    Serilog.Log.Warning("Resource {StyleKey} not found for ToastService. Using fallback style.", styleKey);
                }

                _container.Children.Add(border);

                // Auto-remove after animation (roughly 4 seconds based on XAML)
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                timer.Tick += (s, e) =>
                {
                    _container.Children.Remove(border);
                    timer.Stop();
                };
                timer.Start();
            });
        }
    }
}