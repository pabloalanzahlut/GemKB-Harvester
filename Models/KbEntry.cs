using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class KbEntry
    {
        [Key]
        public int Id { get; set; }
        public string KbId { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime LastModified { get; set; } = DateTime.Now;
        public string SourceHash { get; set; } = string.Empty;
        public string Checksum { get; set; } = string.Empty;
    }
}