using System;

namespace GemKBHarvester.Core.Models
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string MachineName { get; set; } = Environment.MachineName;
    }

    public class KbEntryEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string EncryptedContent { get; set; } = string.Empty;
        public string Theme { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string SourceFile { get; set; } = string.Empty;
        public string Checksum { get; set; } = string.Empty;
    }
    public class FinancialTransaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = "Uncategorized";
        public string Source { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public bool IsVerified { get; set; }
        public Guid? RuleId { get; set; }
    }

    public class TransactionRule
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Pattern { get; set; } = string.Empty;
        public string TargetCategory { get; set; } = string.Empty;
        public bool IsRegex { get; set; }
        public int Priority { get; set; }
    }
}
