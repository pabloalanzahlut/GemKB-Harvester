using System;

namespace FinanzasPersonal.Models
{
    public class ExportMetadata
    {
        public DateTime ExportDate { get; set; } = DateTime.Now;

        public string DataVersion { get; set; } = "1.0";

        public int RecordCount { get; set; }

        public string ExportFormat { get; set; } = string.Empty;

        public string SourcePath { get; set; } = string.Empty;

        public string IntegrityHash { get; set; } = string.Empty;

        public DateTime? DataStartDate { get; set; }

        public DateTime? DataEndDate { get; set; }

        public string ExportReason { get; set; } = string.Empty;
    }
}
