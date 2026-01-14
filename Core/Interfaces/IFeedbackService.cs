using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IFeedbackService
    {
        Task SubmitFeedbackAsync(string feedbackType, string message, string email);
    }
}