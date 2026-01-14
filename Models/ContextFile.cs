using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class ContextFile
    {
        [Key]
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public string Checksum { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime AddedDate { get; set; } = DateTime.Now;
        public bool IsEncrypted { get; set; }
        public string ExtractedText { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public string? Tags { get; set; }
    }
}