using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class QueueItem
    {
        [Key]
        public int Id { get; set; }
        public string VideoUrl { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // e.g., Pending, Processing, Completed, Error
        public double Progress { get; set; }
        public string Log { get; set; } = string.Empty;
        public DateTime AddedDate { get; set; } = DateTime.Now;
        public DateTime? CompletedDate { get; set; }
        public string OutputFilePath { get; set; } = string.Empty;
    }
}