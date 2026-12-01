using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public class SystemMonitorService
    {
        private readonly string _logFolder;
        private readonly string _logFilePath;
        private readonly List<LogEntry> _logEntries = new();

        public SystemMonitorService()
        {
            var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _logFolder = Path.Combine(appDataFolder, "FinanzasPersonal", "logs");
            _logFilePath = Path.Combine(_logFolder, $"system_{DateTime.UtcNow:yyyyMMdd}.log");
            Directory.CreateDirectory(_logFolder);
        }

        public void LogInfo(string component, string message, Dictionary<string, object>? context = null)
        {
            Log(component, LogLevel.Info, message, context);
        }

        public void LogWarning(string component, string message, Dictionary<string, object>? context = null)
        {
            Log(component, LogLevel.Warning, message, context);
        }

        public void LogError(string component, string message, Exception? exception = null, Dictionary<string, object>? context = null)
        {
            var detailedContext = context ?? new Dictionary<string, object>();
            if (exception != null)
            {
                detailedContext["ExceptionType"] = exception.GetType().Name;
                detailedContext["ExceptionMessage"] = exception.Message;
                detailedContext["StackTrace"] = exception.StackTrace ?? "No disponible";
            }
            Log(component, LogLevel.Error, message, detailedContext);
        }

        public void LogPerformance(string component, string operation, TimeSpan duration, Dictionary<string, object>? context = null)
        {
            var perfContext = context ?? new Dictionary<string, object>();
            perfContext["DurationMs"] = duration.TotalMilliseconds;
            perfContext["DurationFormatted"] = duration.ToString(@"hh\:mm\:ss\.fff");
            Log(component, LogLevel.Performance, operation, perfContext);
        }

        private void Log(string component, LogLevel level, string message, Dictionary<string, object>? context)
        {
            var entry = new LogEntry
            {
                Timestamp = DateTime.UtcNow,
                Level = level,
                Component = component,
                Message = message,
                Context = context ?? new Dictionary<string, object>(),
                ProcessId = Process.GetCurrentProcess().Id,
                ThreadId = Environment.CurrentManagedThreadId
            };

            _logEntries.Add(entry);
            WriteLogEntry(entry);
        }

        private void WriteLogEntry(LogEntry entry)
        {
            try
            {
                var logLine = JsonSerializer.Serialize(entry);
                lock (_logFolder)
                {
                    File.AppendAllText(_logFilePath, logLine + Environment.NewLine);
                }
            }
            catch
            {
            }
        }

        public List<LogEntry> GetRecentLogs(int count = 100)
        {
            return _logEntries.TakeLast(count).ToList();
        }

        public List<LogEntry> GetLogsByComponent(string component)
        {
            return _logEntries.Where(e => e.Component == component).ToList();
        }

        public List<LogEntry> GetLogsByLevel(LogLevel level)
        {
            return _logEntries.Where(e => e.Level == level).ToList();
        }

        public SystemStatus GetSystemStatus()
        {
            var process = Process.GetCurrentProcess();
            var memory = process.WorkingSet64;
            var cpuTime = process.TotalProcessorTime;

            return new SystemStatus
            {
                MemoryUsageMB = Math.Round(memory / (1024.0 * 1024.0), 2),
                CpuTimeSeconds = cpuTime.TotalSeconds,
                ProcessId = process.Id,
                ThreadCount = process.Threads.Count,
                LogEntriesCount = _logEntries.Count,
                LastUpdated = DateTime.UtcNow
            };
        }

        public Task<HealthCheckResult> RunHealthCheckAsync()
        {
            var result = new HealthCheckResult();
            result.Checks = new List<HealthCheckItem>();

            try
            {
                var process = Process.GetCurrentProcess();
                var memoryMB = process.WorkingSet64 / (1024.0 * 1024.0);

                result.Checks.Add(new HealthCheckItem
                {
                    Name = "Memory Usage",
                    Status = memoryMB < 500 ? HealthStatus.Healthy : HealthStatus.Warning,
                    Message = $"Using {Math.Round(memoryMB, 2)} MB"
                });

                result.Checks.Add(new HealthCheckItem
                {
                    Name = "Log File",
                    Status = File.Exists(_logFilePath) ? HealthStatus.Healthy : HealthStatus.Unhealthy,
                    Message = _logFilePath
                });

                result.Checks.Add(new HealthCheckItem
                {
                    Name = "Log Entries",
                    Status = _logEntries.Count < 10000 ? HealthStatus.Healthy : HealthStatus.Warning,
                    Message = $"{_logEntries.Count} entries logged"
                });

                result.IsHealthy = result.Checks.All(c => c.Status != HealthStatus.Unhealthy);
                result.IsSuccess = true;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"Health check failed: {ex.Message}";
            }

            return System.Threading.Tasks.Task.FromResult(result);
        }
    }

    public enum LogLevel
    {
        Info,
        Warning,
        Error,
        Performance
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public LogLevel Level { get; set; }
        public string Component { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, object> Context { get; set; } = new();
        public int ProcessId { get; set; }
        public int ThreadId { get; set; }
    }

    public class SystemStatus
    {
        public double MemoryUsageMB { get; set; }
        public double CpuTimeSeconds { get; set; }
        public int ProcessId { get; set; }
        public int ThreadCount { get; set; }
        public int LogEntriesCount { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public enum HealthStatus
    {
        Healthy,
        Warning,
        Unhealthy
    }

    public class HealthCheckItem
    {
        public string Name { get; set; } = string.Empty;
        public HealthStatus Status { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class HealthCheckResult
    {
        public bool IsSuccess { get; set; }
        public bool IsHealthy { get; set; }
        public List<HealthCheckItem> Checks { get; set; } = new();
        public string? ErrorMessage { get; set; }
    }
}