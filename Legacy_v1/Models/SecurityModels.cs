using System;
using System.Collections.Generic;

namespace GemKBHarvester.Models
{
    public class ChecksumManifest
    {
        public Dictionary<string, ChecksumEntry> Entries { get; set; } = new();
    }

    public class ChecksumEntry
    {
        public string FilePath { get; set; } = string.Empty;
        public string Checksum { get; set; } = string.Empty;
        public DateTime LastVerified { get; set; }
        public DateTime LastModified { get; set; }
    }
}
