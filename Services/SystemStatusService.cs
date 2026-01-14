using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;
using Serilog;

namespace FinanzasPersonal.Services
{
    public class SystemStatusService : ISystemStatusService
    {
        public Task<int> GetInputFileCountAsync(string inputPath)
        {
            return Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(inputPath)) return 0;
                    return Directory.GetFiles(inputPath, "*.txt", SearchOption.TopDirectoryOnly).Length;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error counting input files in {Path}", inputPath);
                    return 0;
                }
            });
        }

        public Task<(double FreeSpaceGb, string Status, string Message)> GetDiskSpaceStatusAsync(string outputPath, long warningThresholdGb, long criticalThresholdGb)
        {
            return Task.Run(() =>
            {
                try
                {
                    var pathRoot = Path.GetPathRoot(Path.GetFullPath(outputPath));
                    if (string.IsNullOrEmpty(pathRoot)) return (0, "Unknown", "Invalid Path");

                    var driveInfo = new DriveInfo(pathRoot);
                    double freeSpaceGb = driveInfo.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);

                    if (freeSpaceGb < criticalThresholdGb)
                    {
                        return (freeSpaceGb, "Critical", "Espacio crítico en disco");
                    }
                    else if (freeSpaceGb < warningThresholdGb)
                    {
                        return (freeSpaceGb, "Warning", "Espacio bajo en disco");
                    }
                    return (freeSpaceGb, "Normal", "Sistema operativo normal");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error checking disk space for {Path}", outputPath);
                    return (0, "Error", "Error checking disk");
                }
            });
        }
    }
}