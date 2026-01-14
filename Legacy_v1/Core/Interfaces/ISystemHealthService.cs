using System.Collections.Generic;
using System.Threading.Tasks;

namespace GemKBHarvester.Core.Interfaces
{
    public interface ISystemHealthService
    {
        Task<HealthReport> RunFullHealthCheckAsync();
        Task<bool> RepairIntegrityAsync();
    }

    public class HealthReport
    {
        public bool IsHealthy { get; set; }
        public List<string> Findings { get; set; } = new();
        public int FilesChecked { get; set; }
        public int CorruptedFiles { get; set; }
        public bool DatabaseIntegrated { get; set; }
    }
}
