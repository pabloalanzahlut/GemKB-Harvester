using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace FinanzasPersonal.Views.Components
{
    public partial class ToastNotification : UserControl
    {
        private DispatcherTimer? _autoCloseTimer;

        public ToastNotification()
        {
            InitializeComponent();
        }

        public enum ToastType
        {
            Success,
            Error,
            Warning,
            Info
        }

        public void Show(string title, string message, ToastType type = ToastType.Success, int durationSeconds = 4)
        {
            TitleText.Text = title;
            MessageText.Text = message;
            
            // Configure appearance based on type
            switch (type)
            {
                case ToastType.Success:
                    IconText.Text = "✓";
                    ((Border)IconText.Parent).Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10AC84"));
                    break;
                case ToastType.Error:
                    IconText.Text = "✕";
                    ((Border)IconText.Parent).Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EE5A6F"));
                    break;
                case ToastType.Warning:
                    IconText.Text = "⚠";
                    ((Border)IconText.Parent).Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F79F1F"));
                    break;
                case ToastType.Info:
                    IconText.Text = "ℹ";
                    ((Border)IconText.Parent).Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5F27CD"));
                    break;
            }

            // Slide in animation
            var slideIn = new DoubleAnimation
            {
                From = 50,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(400),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(400),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            ToastTransform.BeginAnimation(TranslateTransform.YProperty, slideIn);
            ToastBorder.BeginAnimation(OpacityProperty, fadeIn);

            // Auto-close timer
            _autoCloseTimer?.Stop();
            _autoCloseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(durationSeconds)
            };
            _autoCloseTimer.Tick += (s, e) =>
            {
                _autoCloseTimer.Stop();
                Hide();
            };
            _autoCloseTimer.Start();
        }

        public void Hide()
        {
            var slideOut = new DoubleAnimation
            {
                From = 0,
                To = 50,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            var fadeOut = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };

            fadeOut.Completed += (s, e) =>
            {
                // Remove from parent
                if (Parent is Panel panel)
                {
                    panel.Children.Remove(this);
                }
            };

            ToastTransform.BeginAnimation(TranslateTransform.YProperty, slideOut);
            ToastBorder.BeginAnimation(OpacityProperty, fadeOut);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _autoCloseTimer?.Stop();
            Hide();
        }
    }

    /// <summary>
    /// F-04: Toast notification manager for showing notifications in a container
    /// - Stack limited to 3 notifications
    /// - Auto-close after 3 seconds
    /// - Click to close immediately
    /// </summary>
    public static class ToastManager
    {
        private static Panel? _container;
        private const int MaxStackSize = 3;

        public static void Initialize(Panel container)
        {
            _container = container;
        }

        public static void ShowSuccess(string title, string message, int duration = 3)
        {
            ShowToast(title, message, ToastNotification.ToastType.Success, duration);
        }

        public static void ShowError(string title, string message, int duration = 3)
        {
            ShowToast(title, message, ToastNotification.ToastType.Error, duration);
        }

        public static void ShowWarning(string title, string message, int duration = 3)
        {
            ShowToast(title, message, ToastNotification.ToastType.Warning, duration);
        }

        public static void ShowInfo(string title, string message, int duration = 3)
        {
            ShowToast(title, message, ToastNotification.ToastType.Info, duration);
        }

        private static void ShowToast(string title, string message, ToastNotification.ToastType type, int duration)
        {
            if (_container == null)
            {
                throw new InvalidOperationException("ToastManager not initialized. Call Initialize() first.");
            }

            // F-04: Stack limit - Remove oldest if at max capacity
            while (_container.Children.Count >= MaxStackSize)
            {
                if (_container.Children[0] is ToastNotification oldestToast)
                {
                    oldestToast.Hide();
                }
                else
                {
                    _container.Children.RemoveAt(0);
                }
            }

            var toast = new ToastNotification();
            // Insert at top (index 0) so newest appears first
            _container.Children.Insert(0, toast);
            toast.Show(title, message, type, duration);
        }
    }
}
