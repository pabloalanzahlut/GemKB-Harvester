using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace FinanzasPersonal.Views.Components
{
    public partial class LoadingOverlay : UserControl
    {
        public LoadingOverlay()
        {
            InitializeComponent();
        }

        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(nameof(Message), typeof(string), typeof(LoadingOverlay),
                new PropertyMetadata("Cargando...", OnMessageChanged));

        public string Message
        {
            get => (string)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        private static void OnMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is LoadingOverlay overlay)
            {
                overlay.LoadingMessage.Text = e.NewValue?.ToString() ?? "Cargando...";
            }
        }

        public static readonly DependencyProperty IsLoadingProperty =
            DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(LoadingOverlay),
                new PropertyMetadata(false, OnIsLoadingChanged));

        public bool IsLoading
        {
            get => (bool)GetValue(IsLoadingProperty);
            set => SetValue(IsLoadingProperty, value);
        }

        private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is LoadingOverlay overlay)
            {
                bool isLoading = (bool)e.NewValue;
                
                if (isLoading)
                {
                    overlay.Show();
                }
                else
                {
                    overlay.Hide();
                }
            }
        }

        public void Show()
        {
            OverlayGrid.Visibility = Visibility.Visible;
            
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            
            OverlayGrid.BeginAnimation(OpacityProperty, fadeIn);
        }

        public void Hide()
        {
            var fadeOut = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(200),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            
            fadeOut.Completed += (s, e) =>
            {
                OverlayGrid.Visibility = Visibility.Collapsed;
            };
            
            OverlayGrid.BeginAnimation(OpacityProperty, fadeOut);
        }

        public void ShowWithProgress(string message)
        {
            Message = message;
            LoadingProgress.Visibility = Visibility.Visible;
            Show();
        }

        public void SetSubMessage(string subMessage)
        {
            if (!string.IsNullOrWhiteSpace(subMessage))
            {
                SubMessage.Text = subMessage;
                SubMessage.Visibility = Visibility.Visible;
            }
            else
            {
                SubMessage.Visibility = Visibility.Collapsed;
            }
        }
    }
}
