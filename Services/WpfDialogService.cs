using System.Diagnostics;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using FinanzasPersonal.Views;

namespace FinanzasPersonal.Services
{
    public class WpfDialogService : IDialogService
    {
        private readonly System.IServiceProvider _serviceProvider;

        public WpfDialogService(System.IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void ShowFeedbackDialog()
        {
            var feedbackService = _serviceProvider.GetRequiredService<IFeedbackService>();
            var dialog = new FeedbackDialog(feedbackService);
            dialog.Owner = Application.Current.MainWindow;
            dialog.ShowDialog();
        }

        public void ShowSettings()
        {
            // SettingsWindow removed for compilation fix
            MessageBox.Show("Settings window is currently unavailable.", "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
            // var settingsWindow = ActivatorUtilities.CreateInstance<SettingsWindow>(_serviceProvider);
            // settingsWindow.Owner = Application.Current.MainWindow;
            // settingsWindow.ShowDialog();
        }

        public void ShowHelp()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "TROUBLESHOOTING.md",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch { /* Log error or show toast */ }
        }
    }
}