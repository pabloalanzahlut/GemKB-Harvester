namespace FinanzasPersonal.Core.Interfaces
{
    public interface IToastNotificationService
    {
        void ShowSuccess(string message);
        void ShowError(string message);
        void ShowInfo(string message);
    }
}
