using System;

namespace FinanzasPersonal.Models
{
    public class ContextFile
    {
        public string Id { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string Checksum { get; set; }
        public DateTime DateAdded { get; set; }
        public string ContentPreview { get; set; }
    }
}