using System;

namespace FinanzasPersonal.Models
{
    public class ContextFile
    {
        public string Path { get; set; } = string.Empty;
        public DateTime LoadedAt { get; set; }
    }
}
