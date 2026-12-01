using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KdpMasterSuite.Core.Utilities
{
    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly string _logDirectory;
        private readonly int _maxFileSizeInMB;
        private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();

        public FileLoggerProvider(string logDirectory, int maxFileSizeInMB = 5)
        {
            _logDirectory = logDirectory;
            _maxFileSizeInMB = maxFileSizeInMB;
            Directory.CreateDirectory(_logDirectory);
        }

        public ILogger CreateLogger(string categoryName)
        {
            return _loggers.GetOrAdd(categoryName, name => new FileLogger(name, _logDirectory, _maxFileSizeInMB));
        }

        public void Dispose()
        {
            _loggers.Clear();
        }
    }

    public class FileLogger : ILogger
    {
        private readonly string _name;
        private readonly string _logDirectory;
        private readonly int _maxFileSizeInMB;
        private readonly object _lock = new();
        private string _currentFilePath;

        public FileLogger(string name, string logDirectory, int maxFileSizeInMB)
        {
            _name = name;
            _logDirectory = logDirectory;
            _maxFileSizeInMB = maxFileSizeInMB;
            _currentFilePath = GetLogFilePath();
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var message = formatter(state, exception);
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow.ToString("O"),
                Level = logLevel.ToString(),
                Category = _name,
                EventId = eventId.Id,
                Message = message,
                Exception = exception?.ToString()
            };

            var json = JsonSerializer.Serialize(logEntry) + Environment.NewLine;

            lock (_lock)
            {
                RotateLogFileIfNeeded();
                File.AppendAllText(_currentFilePath, json);
            }
        }

        private string GetLogFilePath()
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            return Path.Combine(_logDirectory, $"log_{timestamp}.json");
        }

        private void RotateLogFileIfNeeded()
        {
            if (!File.Exists(_currentFilePath))
                return;

            var fileInfo = new FileInfo(_currentFilePath);
            if (fileInfo.Length >= _maxFileSizeInMB * 1024 * 1024)
            {
                _currentFilePath = GetLogFilePath();
            }
        }
    }
}
