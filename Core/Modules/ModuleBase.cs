using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Modules
{
    public abstract class ModuleBase : IModule
    {
        protected ModuleErrorInfo? _lastError;
        protected readonly object _stateLock = new();

        public string ModuleName { get; protected set; } = "";
        public string ModuleVersion { get; protected set; } = "1.0.0";
        public bool IsCritical { get; protected set; } = false;

        private ModuleState _state = ModuleState.NotInitialized;
        public ModuleState State
        {
            get
            {
                lock (_stateLock)
                {
                    return _state;
                }
            }
            protected set
            {
                lock (_stateLock)
                {
                    var previousState = _state;
                    _state = value;
                    OnStateChanged(new ModuleStateChangedEventArgs
                    {
                        ModuleName = ModuleName,
                        PreviousState = previousState,
                        NewState = value,
                        Timestamp = DateTime.Now
                    });
                }
            }
        }

        public event EventHandler<ModuleStateChangedEventArgs>? StateChanged;
        public event EventHandler<ModuleErrorEventArgs>? ErrorOccurred;

        public abstract Task InitializeAsync();
        public abstract Task ShutdownAsync();
        public abstract Task<ModuleHealthResult> GetHealthAsync();

        public virtual Task<ModuleErrorInfo> GetLastErrorAsync()
        {
            return Task.FromResult(_lastError ?? new ModuleErrorInfo
            {
                ErrorTime = DateTime.Now,
                ErrorMessage = "No errors recorded",
                ErrorType = "None",
                IsRecoverable = true
            });
        }

        protected virtual void OnStateChanged(ModuleStateChangedEventArgs e)
        {
            StateChanged?.Invoke(this, e);
            LogModuleStateChange(e);
        }

        protected virtual void OnErrorOccurred(ModuleErrorInfo errorInfo)
        {
            _lastError = errorInfo;
            var eventArgs = new ModuleErrorEventArgs
            {
                ModuleName = ModuleName,
                ErrorInfo = errorInfo,
                Timestamp = DateTime.Now
            };
            ErrorOccurred?.Invoke(this, eventArgs);
            LogModuleError(errorInfo);

            if (IsCritical && errorInfo.RecoveryAction == RecoveryAction.None)
            {
                HandleCriticalError(errorInfo);
            }
        }

        protected virtual void HandleError(Exception exception, string context = "", bool isRecoverable = true)
        {
            var errorInfo = new ModuleErrorInfo
            {
                ErrorTime = DateTime.Now,
                ErrorMessage = $"{context}: {exception.Message}",
                ErrorType = exception.GetType().Name,
                StackTrace = exception.StackTrace ?? "",
                IsRecoverable = isRecoverable,
                RecoveryAction = isRecoverable ? RecoveryAction.Retry : RecoveryAction.Skip
            };

            OnErrorOccurred(errorInfo);
        }

        protected virtual void HandleCriticalError(ModuleErrorInfo errorInfo)
        {
            State = ModuleState.Error;
        }

        protected virtual async Task<T> ExecuteSafelyAsync<T>(
            Func<Task<T>> action,
            string context = "",
            T defaultValue = default!)
        {
            try
            {
                return await action();
            }
            catch (Exception ex)
            {
                HandleError(ex, context);
                return defaultValue;
            }
        }

        protected virtual async Task ExecuteSafelyAsync(
            Func<Task> action,
            string context = "")
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                HandleError(ex, context);
            }
        }

        protected virtual void LogModuleStateChange(ModuleStateChangedEventArgs e)
        {
            string stateTransition = $"{e.PreviousState} -> {e.NewState}";
            var logLevel = GetLogLevelForState(e.NewState);
            ModuleLogger.Log(ModuleName, $"State changed: {stateTransition}", logLevel);
        }

        protected virtual void LogModuleError(ModuleErrorInfo errorInfo)
        {
            var message = $"[{errorInfo.ErrorType}] {errorInfo.ErrorMessage}";
            ModuleLogger.Log(ModuleName, message, LogLevel.Error, errorInfo.StackTrace);
        }

        private LogLevel GetLogLevelForState(ModuleState state)
        {
            return state switch
            {
                ModuleState.Error => LogLevel.Error,
                ModuleState.Warning => LogLevel.Warning,
                ModuleState.Running => LogLevel.Info,
                ModuleState.Initializing => LogLevel.Debug,
                ModuleState.Stopped => LogLevel.Info,
                ModuleState.Disabled => LogLevel.Info,
                _ => LogLevel.Debug
            };
        }
    }

    public enum LogLevel
    {
        Debug = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
        Critical = 4
    }

    public static class ModuleLogger
    {
        private static readonly object _logLock = new();

        public static void Log(string moduleName, string message, LogLevel level = LogLevel.Info, string? additionalData = null)
        {
            lock (_logLock)
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                var levelStr = level.ToString().ToUpper().PadRight(8);
                var moduleStr = $"[{moduleName}]".PadRight(25);
                var logLine = $"{timestamp} | {levelStr} | {moduleStr} | {message}";

                System.Diagnostics.Debug.WriteLine(logLine);

                if (additionalData != null)
                {
                    System.Diagnostics.Debug.WriteLine($"{timestamp} | {levelStr} | {moduleStr} | Additional: {additionalData}");
                }

                WriteToDisk(timestamp, moduleName, message, level, additionalData);
            }
        }

        private static void WriteToDisk(string timestamp, string moduleName, string message, LogLevel level, string? additionalData)
        {
            try
            {
                var logDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (!System.IO.Directory.Exists(logDir))
                {
                    System.IO.Directory.CreateDirectory(logDir);
                }

                var logFile = System.IO.Path.Combine(logDir, $"module_errors_{DateTime.Now:yyyyMMdd}.log");
                if (level >= LogLevel.Error)
                {
                    var logEntry = $"{timestamp} | {level} | {moduleName} | {message}";
                    if (!string.IsNullOrEmpty(additionalData))
                    {
                        logEntry += Environment.NewLine + $"StackTrace: {additionalData}";
                    }
                    System.IO.File.AppendAllText(logFile, logEntry + Environment.NewLine);
                }
            }
            catch
            {
            }
        }
    }
}
