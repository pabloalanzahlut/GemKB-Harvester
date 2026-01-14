using System;
using System.IO;
using GemKBHarvester.Core.Interfaces;
using Serilog;
using Serilog.Events;

namespace GemKBHarvester.Infrastructure.Logging
{
    public class AuditService : IAuditService
    {
        public AuditService()
        {
            var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "audit-.log");
            
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(logPath, 
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        public void LogInformation(string message, params object[] args)
        {
            Log.Information(message, args);
        }

        public void LogWarning(string message, params object[] args)
        {
            Log.Warning(message, args);
        }

        public void LogError(string message, Exception? ex = null, params object[] args)
        {
            if (ex != null)
                Log.Error(ex, message, args);
            else
                Log.Error(message, args);
        }

        public void LogAudit(string action, string user, string details)
        {
            Log.Information("AUDIT | Action: {Action} | User: {User} | Details: {Details}", action, user, details);
        }
    }
}
