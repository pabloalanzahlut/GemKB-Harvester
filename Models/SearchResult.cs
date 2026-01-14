using System;

namespace FinanzasPersonal.Models
{
    public class SearchResult
    {
        public string Title { get; set; } = string.Empty;
        public string Snippet { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty; // File path or URL
        public string Domain { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }
}