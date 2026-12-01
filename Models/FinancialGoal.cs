using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class FinancialGoal
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal TargetAmount { get; set; }
        public decimal CurrentAmount { get; set; }
        public DateTime TargetDate { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsCompleted { get; set; }
        public string Category { get; set; } = string.Empty;
        public int Priority { get; set; }
    }

    public class FinancialSummaryMetrics
    {
        public decimal MonthlySavings { get; set; }
        public decimal NetCashFlow { get; set; }
        public double DebtToAssetRatio { get; set; }
        public int HealthScore { get; set; }
        public string HealthScoreMessage { get; set; } = string.Empty;
        public string ContextualMessage { get; set; } = string.Empty;
        public bool HasAlerts { get; set; }
    }

    public class NotificationItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsRead { get; set; }
        public string ActionCommand { get; set; } = string.Empty;
        public object ActionParameter { get; set; }
    }

    public enum NotificationType
    {
        Info,
        Warning,
        Success,
        Error,
        ActionRequired
    }
}
