using Microsoft.Extensions.Logging;
using Serilog;

namespace FinanzasPersonal.Core.Logging
{
    public interface IAppLogger
    {
        void LogInfo(string message, params object[] args);
        void LogWarning(string message, params object[] args);
        void LogError(string message, Exception? exception = null, params object[] args);
        void LogDebug(string message, params object[] args);
        void LogCritical(string message, Exception? exception = null, params object[] args);
    }

    public sealed class AppLogger : IAppLogger, IDisposable
    {
        private readonly ILogger<AppLogger> _logger;
        private readonly Serilog.ILogger _serilogLogger;
        private bool _disposed;

        public AppLogger()
        {
            var loggerFactory = LoggerFactory.Create(builder =>
            {
                builder.AddSerilog();
                builder.SetMinimumLevel(LogLevel.Information);
            });
            _logger = loggerFactory.CreateLogger<AppLogger>();
            _serilogLogger = Log.ForContext<AppLogger>();
        }

        public void LogInfo(string message, params object[] args)
        {
            try { _logger.LogInformation(message, args); }
            catch { /* Silenciar errores de logging */ }
        }

        public void LogWarning(string message, params object[] args)
        {
            try { _logger.LogWarning(message, args); }
            catch { }
        }

        public void LogError(string message, Exception? exception = null, params object[] args)
        {
            try
            {
                if (exception != null)
                    _logger.LogError(exception, message, args);
                else
                    _logger.LogError(message, args);
            }
            catch { }
        }

        public void LogDebug(string message, params object[] args)
        {
            try { _logger.LogDebug(message, args); }
            catch { }
        }

        public void LogCritical(string message, Exception? exception = null, params object[] args)
        {
            try
            {
                if (exception != null)
                    _logger.LogCritical(exception, message, args);
                else
                    _logger.LogCritical(message, args);
            }
            catch { }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                Log.CloseAndFlush();
            }
        }
    }

    public static class LoggerFactory
    {
        private static IAppLogger? _instance;
        private static readonly object _lock = new();

        public static IAppLogger Instance
        {
            get
            {
                lock (_lock)
                {
                    _instance ??= new AppLogger();
                    return _instance;
                }
            }
        }

        public static void Reset()
        {
            lock (_lock)
            {
                (_instance as IDisposable)?.Dispose();
                _instance = null;
            }
        }
    }
}
