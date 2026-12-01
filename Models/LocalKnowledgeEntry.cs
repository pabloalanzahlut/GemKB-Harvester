using System;
using System.Collections.Generic;

namespace FinanzasPersonal.Models
{
    public class LocalKnowledgeEntry
    {
        public int Id { get; set; }
        public string KbId { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Tags { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
