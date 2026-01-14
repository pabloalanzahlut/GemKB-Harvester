using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FinanzasPersonal.Services
{
    public class MonitoringService : IMonitoringService
    {
        private readonly FinanzasDbContext _dbContext;
        private readonly IServiceProvider _serviceProvider;

        public MonitoringService(FinanzasDbContext dbContext, IServiceProvider serviceProvider)
        {
            _dbContext = dbContext;
            _serviceProvider = serviceProvider;
        }

        public void TrackLatency(string operation, long milliseconds)
        {
            // Log metrics for future analysis (e.g., Application Insights or Prometheus style)
            Log.Information("METRIC | {Operation} | {Latency}ms", operation, milliseconds);

            // Bottleneck Detection: Log warning if latency is high
            if (milliseconds > 500)
            {
                Log.Warning("SLOW OPERATION DETECTED | {Operation} took {Latency}ms. Investigate for optimization.", operation, milliseconds);
            }
        }

        public async Task<SystemHealthReport> RunHealthCheckAsync()
        {
            var report = new SystemHealthReport();

            // Check Database
            try
            {
                report.IsDbHealthy = await _dbContext.Database.CanConnectAsync();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "HealthCheck: Database is DOWN");
                report.IsDbHealthy = false;
            }

                // Check AI Service
                try
                {
                    // Break circular dependency by resolving lazily
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var aiService = scope.ServiceProvider.GetService<IAIService>();
                        
                        if (aiService is OllamaAIService ollama)
                        {
                            report.IsAiHealthy = await ollama.IsOllamaRunningAsync();
                        }
                        else if (aiService != null)
                        {
                            report.IsAiHealthy = true; // Placeholder for other AI services
                        }
                        else
                        {
                            report.IsAiHealthy = false;
                        }
                    }
                }
            catch (Exception ex)
            {
                Log.Error(ex, "HealthCheck: AI Service is DOWN");
                report.IsAiHealthy = false;
            }

            // Check Disk Space
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory) ?? "C:");
                report.DiskSpaceRemainingGb = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            }
            catch
            {
                report.DiskSpaceRemainingGb = -1;
            }

            // Performance Metrics
            try
            {
                var process = Process.GetCurrentProcess();
                report.MemoryUsageMb = process.PrivateMemorySize64 / (1024.0 * 1024.0);
                
                // CPU calculation - simplistic approach for a health check
                var startTime = DateTime.UtcNow;
                var startCpuUsage = process.TotalProcessorTime;
                await Task.Delay(100);
                var endTime = DateTime.UtcNow;
                var endCpuUsage = process.TotalProcessorTime;
                
                var cpuUsedMs = (endCpuUsage - startCpuUsage).TotalMilliseconds;
                var totalMsPassed = (endTime - startTime).TotalMilliseconds;
                var cpuUsageTotal = cpuUsedMs / (Environment.ProcessorCount * totalMsPassed);
                report.CpuUsagePercentage = Math.Min(cpuUsageTotal * 100, 100);
            }
            catch
            {
                report.MemoryUsageMb = -1;
                report.CpuUsagePercentage = -1;
            }

            Log.Information("HealthCheck Status: DB {DB}, AI {AI}, Disk {Disk}GB", 
                report.IsDbHealthy ? "UP" : "DOWN", 
                report.IsAiHealthy ? "UP" : "DOWN", 
                report.DiskSpaceRemainingGb.ToString("F2"));

            return report;
        }
    }
}
