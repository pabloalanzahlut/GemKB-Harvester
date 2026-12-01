using System;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IToastNotificationService
    {
        void ShowSuccess(string message);
        void ShowError(string message);
        void ShowInfo(string message);
        void ShowWarning(string message);
    }

    public interface ILogService
    {
        void AddLogEntry(string level, string message);
        void LogInfo(string message);
        void LogSuccess(string message);
        void LogWarning(string message);
        void LogError(string message, Exception? ex = null);
    }
}
