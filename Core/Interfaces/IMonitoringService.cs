using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IMonitoringService
    {
        void TrackLatency(string operation, long milliseconds);
        Task<SystemHealthReport> RunHealthCheckAsync();
    }

    public class SystemHealthReport
    {
        public bool IsDbHealthy { get; set; }
        public bool IsAiHealthy { get; set; }
        public double DiskSpaceRemainingGb { get; set; }
        public double MemoryUsageMb { get; set; }
        public double CpuUsagePercentage { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public bool IsOverallHealthy => IsDbHealthy && IsAiHealthy && DiskSpaceRemainingGb > 0.1;
    }
}
