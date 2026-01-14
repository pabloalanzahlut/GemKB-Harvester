using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using FinanzasPersonal.Core.Logging;
using FinanzasPersonal.Core.Models;

namespace FinanzasPersonal.Core.ViewModels
{
    public class LogViewerViewModel : BaseViewModel
    {
        public ObservableCollection<LogEntry> LogEntries { get; }

        public IRelayCommand ClearLogCommand { get; }

        public LogViewerViewModel()
        {
            LogEntries = new ObservableCollection<LogEntry>();
            ClearLogCommand = new RelayCommand(ClearLog);

            ObservableLogSink.OnLogEntry += AddLogEntry;
        }

        private void AddLogEntry(LogEntry entry)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                LogEntries.Insert(0, entry); // Add to top for recent-first view
                if (LogEntries.Count > 500) // Limit collection size for performance
                {
                    LogEntries.RemoveAt(LogEntries.Count - 1);
                }
            });
        }

        private void ClearLog() => LogEntries.Clear();
    }
}