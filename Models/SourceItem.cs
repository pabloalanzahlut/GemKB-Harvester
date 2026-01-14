using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class SourceItem
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = "Folder"; // Folder, URL, Channel
        public string Value { get; set; } = string.Empty; // Path or URL
        public bool IsActive { get; set; } = true;
        public DateTime LastChecked { get; set; } = DateTime.MinValue;
    }
}