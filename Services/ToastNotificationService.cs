using System;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Services; // Ensure access to ToastService static class if needed, or implement fresh

namespace FinanzasPersonal.Services
{
    public class ToastNotificationService : IToastNotificationService
    {
        public void ShowSuccess(string message)
        {
            ToastService.ShowSuccess(message);
        }

        public void ShowError(string message)
        {
            ToastService.ShowError(message);
        }

        public void ShowInfo(string message)
        {
            ToastService.ShowInfo(message);
        }

        public void ShowWarning(string message)
        {
            ToastService.ShowWarning(message);
        }
    }
}
