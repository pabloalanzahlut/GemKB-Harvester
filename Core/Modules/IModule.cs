using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Modules
{
    public interface IModule
    {
        string ModuleName { get; }
        string ModuleVersion { get; }
        ModuleState State { get; }
        bool IsCritical { get; }

        Task InitializeAsync();
        Task ShutdownAsync();
        Task<ModuleHealthResult> GetHealthAsync();
        Task<ModuleErrorInfo> GetLastErrorAsync();

        event EventHandler<ModuleStateChangedEventArgs> StateChanged;
        event EventHandler<ModuleErrorEventArgs> ErrorOccurred;
    }

    public enum ModuleState
    {
        NotInitialized = 0,
        Initializing = 1,
        Running = 2,
        Warning = 3,
        Error = 4,
        Stopped = 5,
        Disabled = 6
    }

    public class ModuleHealthResult
    {
        public bool IsHealthy { get; set; }
        public string Message { get; set; } = "";
        public DateTime LastChecked { get; set; }
        public string AdditionalInfo { get; set; } = "";
    }

    public class ModuleErrorInfo
    {
        public DateTime ErrorTime { get; set; }
        public string ErrorMessage { get; set; } = "";
        public string ErrorType { get; set; } = "";
        public string StackTrace { get; set; } = "";
        public bool IsRecoverable { get; set; }
        public RecoveryAction RecoveryAction { get; set; } = RecoveryAction.None;
    }

    public enum RecoveryAction
    {
        None = 0,
        Retry = 1,
        Restart = 2,
        Fallback = 3,
        Skip = 4
    }

    public class ModuleStateChangedEventArgs : EventArgs
    {
        public string ModuleName { get; set; } = "";
        public ModuleState PreviousState { get; set; }
        public ModuleState NewState { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class ModuleErrorEventArgs : EventArgs
    {
        public string ModuleName { get; set; } = "";
        public ModuleErrorInfo ErrorInfo { get; set; } = new();
        public DateTime Timestamp { get; set; }
    }
}
