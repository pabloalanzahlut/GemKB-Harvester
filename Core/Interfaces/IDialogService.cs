using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IDialogService
    {
        void ShowFeedbackDialog();
        void ShowSettings();
        void ShowHelp();
    }
}