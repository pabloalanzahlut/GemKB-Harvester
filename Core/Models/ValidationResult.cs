using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Resultado de validación estándar
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();
        public string ValidationName { get; set; } = string.Empty;
        public DateTime? ExecutedAt { get; set; }
        public TimeSpan? Duration { get; set; }
        
        public int IssuesFound => Errors.Count + Warnings.Count;
        public int CriticalIssues => Errors.Count;
        public int WarningIssues => Warnings.Count;

        public string GetErrorMessage()
        {
            return string.Join("; ", Errors);
        }

        public string GetFormattedErrors()
        {
            return string.Join(Environment.NewLine, Errors);
        }
    }
}
