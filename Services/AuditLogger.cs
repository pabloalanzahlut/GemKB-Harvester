using System;
using System.IO;
using System.Threading.Tasks;
using Serilog;

namespace FinanzasPersonal.Services
{
    public class AuditLogger : IAuditService
    {
        private readonly ILogger _logger = Log.ForContext<AuditLogger>();
        private readonly string _auditFilePath;

        public AuditLogger()
        {
            _auditFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "audit.log");
            Directory.CreateDirectory(Path.GetDirectoryName(_auditFilePath)!);
        }

        public async Task LogSecurityEventAsync(string eventType, string details, string user = "System")
        {
            var logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | SECURITY | {eventType} | {user} | {details}";
            _logger.Warning("SECURITY EVENT: {EventType} - {Details}", eventType, details);
            await File.AppendAllTextAsync(_auditFilePath, logEntry + Environment.NewLine);
        }

        public async Task LogOperationalEventAsync(string eventType, string details)
        {
            var logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | OP | {eventType} | {details}";
            _logger.Information("OPERATIONAL EVENT: {EventType} - {Details}", eventType, details);
            await File.AppendAllTextAsync(_auditFilePath, logEntry + Environment.NewLine);
        }
    }
}