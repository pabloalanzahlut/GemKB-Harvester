using System;

namespace FinanzasPersonal.Models
{
    public class TranscriptionResult
    {
        public bool Success { get; set; }
        public string VideoId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Transcript { get; set; } = string.Empty;
        public string Error { get; set; } = string.Empty;
    }

    public class SaveResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
    }

    public class ProcessResult
    {
        public bool Success { get; set; }
        public string ProcessedContent { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty;
        public string? Error { get; set; }
    }
}