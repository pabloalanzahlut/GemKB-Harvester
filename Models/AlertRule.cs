using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class AlertRule
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        public decimal Threshold { get; set; }

        public AlertCondition Condition { get; set; } = AlertCondition.GreaterThan;

        public bool IsEnabled { get; set; } = true;

        public AlertPriority Priority { get; set; } = AlertPriority.Medium;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? LastTriggeredAt { get; set; }

        public int TriggerCount { get; set; }
    }

    public enum AlertCondition
    {
        GreaterThan,
        LessThan,
        Equals,
        GreaterThanOrEquals,
        LessThanOrEquals
    }

    public enum AlertPriority
    {
        Low,
        Medium,
        High,
        Critical
    }
}
