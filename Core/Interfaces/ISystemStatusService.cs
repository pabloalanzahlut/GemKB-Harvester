using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ISystemStatusService
    {
        Task<int> GetInputFileCountAsync(string inputPath);
        Task<(double FreeSpaceGb, string Status, string Message)> GetDiskSpaceStatusAsync(string outputPath, long warningThresholdGb, long criticalThresholdGb);
    }
}