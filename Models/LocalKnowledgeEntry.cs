using System;

namespace FinanzasPersonal.Models
{
    public class LocalKnowledgeEntry
    {
        public string KbId { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
