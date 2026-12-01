using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FinanzasPersonal.Views.Components;

namespace FinanzasPersonal.Services
{
    public interface INotificationService
    {
        void ShowSuccess(string title, string message, int durationSeconds = 4);
        void ShowError(string title, string message, int durationSeconds = 6);
        void ShowWarning(string title, string message, int durationSeconds = 5);
        void ShowInfo(string title, string message, int durationSeconds = 4);
        void ShowToast(ToastNotification notification, int durationSeconds = 4);
        void ClearAll();
    }

    public class NotificationService : INotificationService
    {
        private static Panel? _notificationContainer;
        private const int MaxNotifications = 5;
        private static readonly List<ToastNotification> _activeNotifications = new();

        public static void Initialize(Panel container)
        {
            _notificationContainer = container;
        }

        public void ShowSuccess(string title, string message, int durationSeconds = 4)
        {
            ShowToast(CreateToast(title, message, "#10b981", "✓"), durationSeconds);
        }

        public void ShowError(string title, string message, int durationSeconds = 6)
        {
            ShowToast(CreateToast(title, message, "#ef4444", "✕"), durationSeconds);
        }

        public void ShowWarning(string title, string message, int durationSeconds = 5)
        {
            ShowToast(CreateToast(title, message, "#f59e0b", "⚠"), durationSeconds);
        }

        public void ShowInfo(string title, string message, int durationSeconds = 4)
        {
            ShowToast(CreateToast(title, message, "#6366f1", "ℹ"), durationSeconds);
        }

        public void ShowToast(ToastNotification notification, int durationSeconds = 4)
        {
            if (_notificationContainer == null)
            {
                System.Diagnostics.Debug.WriteLine("NotificationService: Container not initialized");
                return;
            }

            Application.Current.Dispatcher.Invoke(() =>
            {
                while (_notificationContainer.Children.Count >= MaxNotifications)
                {
                    if (_notificationContainer.Children[0] is ToastNotification oldest)
                    {
                        RemoveNotification(oldest);
                    }
                    else
                    {
                        _notificationContainer.Children.RemoveAt(0);
                    }
                }

                notification.VerticalAlignment = VerticalAlignment.Top;
                notification.HorizontalAlignment = HorizontalAlignment.Right;
                notification.Margin = new Thickness(0, 10, 10, 0);
                
                notification.Closed += (s, e) => RemoveNotification(notification);
                
                _notificationContainer.Children.Add(notification);
                _activeNotifications.Add(notification);
                
                notification.Show();

                notification.Closed += (s, e) => RemoveNotification(notification);
            });
        }

        public void ClearAll()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var notification in _activeNotifications.ToArray())
                {
                    RemoveNotification(notification);
                }
            });
        }

        private ToastNotification CreateToast(string title, string message, string backgroundColor, string icon)
        {
            var toast = new ToastNotification
            {
                Title = title,
                Message = message,
                Icon = icon,
                Width = 350
            };

            if (FindName("ToastBorder") is Border border)
            {
                border.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(backgroundColor));
            }

            return toast;
        }

        private void RemoveNotification(ToastNotification notification)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_notificationContainer?.Children.Contains(notification) == true)
                {
                    _notificationContainer.Children.Remove(notification);
                }
                _activeNotifications.Remove(notification);
            });
        }
    }
}
