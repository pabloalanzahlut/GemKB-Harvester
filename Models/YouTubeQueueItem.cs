using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class YouTubeQueueItem
    {
        [Key]
        public int Id { get; set; }
        public string VideoUrl { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Processing, Completed, Error
        public int Progress { get; set; }
        public string Log { get; set; } = string.Empty;
        public DateTime AddedDate { get; set; } = DateTime.Now;
    }
}
