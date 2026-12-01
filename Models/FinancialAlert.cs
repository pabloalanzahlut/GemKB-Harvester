using System;

namespace FinanzasPersonal.Models
{
    public class FinancialAlert
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public int RuleId { get; set; }

        public string RuleName { get; set; } = string.Empty;

        public AlertPriority Priority { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public decimal CurrentValue { get; set; }

        public decimal Threshold { get; set; }

        public string Category { get; set; } = string.Empty;

        public DateTime TriggeredAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;

        public bool IsDismissed { get; set; } = false;
    }
}
