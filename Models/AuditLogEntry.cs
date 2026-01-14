using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class AuditLogEntry
    {
        [Key]
        public int Id { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string MachineName { get; set; } = Environment.MachineName;
    }
}