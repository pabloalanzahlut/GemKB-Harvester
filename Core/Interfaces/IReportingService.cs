using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IReportingService
    {
        Task GenerateMonthlyReportAsync(string outputPath);
        Task GenerateUsageReportAsync(string outputPath);
        Task GenerateHtmlReportAsync(string outputPath);
        Task GenerateHtmlReportAsync(string outputPath, string title);
    }
}