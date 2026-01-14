using System;
using Serilog.Core;
using Serilog.Events;
using FinanzasPersonal.Core.Models;

namespace FinanzasPersonal.Core.Logging
{
    public class ObservableLogSink : ILogEventSink
    {
        public static event Action<LogEntry>? OnLogEntry;
        private readonly IFormatProvider? _formatProvider;

        public ObservableLogSink(IFormatProvider? formatProvider = null)
        {
            _formatProvider = formatProvider;
        }

        public void Emit(LogEvent logEvent)
        {
            var entry = new LogEntry
            {
                Timestamp = logEvent.Timestamp.ToString("HH:mm:ss"),
                Level = logEvent.Level.ToString().ToUpper(),
                Message = logEvent.RenderMessage(_formatProvider)
            };
            OnLogEntry?.Invoke(entry);
        }
    }
}