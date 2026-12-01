using System;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    public class YouTubeVideo
    {
        [Key]
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Transcription { get; set; } = string.Empty;
        public DateTime ProcessedDate { get; set; } = DateTime.Now;
    }
}
