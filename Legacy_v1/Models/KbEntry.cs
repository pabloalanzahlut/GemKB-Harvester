using System;

namespace GemKBHarvester.Models
{
    public class KbEntry
    {
        public string KbId { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Domain { get; set; } = "general"; // ej: "italiano", "finanzas"
        public string Subdomain { get; set; } = "";
        public string Level { get; set; } = "N/A";
        public string Content { get; set; } = "";
        public string SourceHash { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Checksum { get; set; } = "";
    }
}