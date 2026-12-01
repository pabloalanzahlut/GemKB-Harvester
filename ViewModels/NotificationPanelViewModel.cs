using CommunityToolkit.Mvvm.ComponentModel;
using FinanzasPersonal.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media;

namespace FinanzasPersonal.ViewModels
{
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error,
        ActionRequired
    }

    public partial class NotificationPanelViewModel : BaseViewModel
    {
        [ObservableProperty]
        private ObservableCollection<NotificationDisplayItem> _notifications = new();

        [ObservableProperty]
        private int _unreadCount;

        [ObservableProperty]
        private bool _hasNotifications;

        public NotificationPanelViewModel()
        {
            LoadNotifications();
        }

        public void LoadNotifications()
        {
            var notifications = GenerateNotifications();
            Notifications = new ObservableCollection<NotificationDisplayItem>(notifications);
            UnreadCount = notifications.Count(n => !n.IsRead);
            HasNotifications = Notifications.Any();
        }

        private List<NotificationDisplayItem> GenerateNotifications()
        {
            var notifications = new List<NotificationDisplayItem>();
            var id = 1;

            notifications.Add(new NotificationDisplayItem
            {
                Id = id++,
                Title = "Transacciones sin categorizar",
                Message = "Tienes 3 transacciones sin categoría. Categorízalas para mejor análisis.",
                Type = NotificationType.Warning,
                CreatedAt = DateTime.Now.AddHours(-2),
                IsRead = false,
                ActionCommand = "CategorizeTransactions"
            });

            notifications.Add(new NotificationDisplayItem
            {
                Id = id++,
                Title = "¡Meta alcanzada!",
                Message = "Has alcanzado tu objetivo de ahorro mensual.",
                Type = NotificationType.Success,
                CreatedAt = DateTime.Now.AddDays(-1),
                IsRead = false,
                ActionCommand = "ViewGoal"
            });

            if (DateTime.Now.Day == 1)
            {
                notifications.Add(new NotificationDisplayItem
                {
                    Id = id++,
                    Title = "Resumen mensual disponible",
                    Message = "Tu reporte financiero de enero está listo para revisar.",
                    Type = NotificationType.Info,
                    CreatedAt = DateTime.Now,
                    IsRead = true,
                    ActionCommand = "ViewReport"
                });
            }

            return notifications;
        }

        public void MarkAsRead(int notificationId)
        {
            var notification = Notifications.FirstOrDefault(n => n.Id == notificationId);
            if (notification != null && !notification.IsRead)
            {
                notification.IsRead = true;
                UnreadCount = Notifications.Count(n => !n.IsRead);
            }
        }

        public void DismissNotification(int notificationId)
        {
            var notification = Notifications.FirstOrDefault(n => n.Id == notificationId);
            if (notification != null)
            {
                Notifications.Remove(notification);
                UnreadCount = Notifications.Count(n => !n.IsRead);
                HasNotifications = Notifications.Any();
            }
        }
    }

    public class NotificationDisplayItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public string ActionCommand { get; set; } = string.Empty;

        public SolidColorBrush IconBackground => Type switch
        {
            NotificationType.Success => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10b981")),
            NotificationType.Warning => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#f59e0b")),
            NotificationType.Error => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#ef4444")),
            NotificationType.ActionRequired => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366f1")),
            _ => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6b7280"))
        };

        public string Icon => Type switch
        {
            NotificationType.Success => "✓",
            NotificationType.Warning => "!",
            NotificationType.Error => "✕",
            NotificationType.ActionRequired => "→",
            _ => "i"
        };

        public string TimeAgo => GetTimeAgo();

        private string GetTimeAgo()
        {
            var diff = DateTime.Now - CreatedAt;
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} h";
            return $"{(int)diff.TotalDays} d";
        }
    }
}
