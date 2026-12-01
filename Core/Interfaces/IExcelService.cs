using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IExcelService
    {
        Task<IEnumerable<Transaction>> ImportTransactionsAsync(string filePath, IProgress<ExcelProgressInfo>? progress = null);
        Task ExportTransactionsAsync(string filePath, IEnumerable<Transaction> transactions, IProgress<ExcelProgressInfo>? progress = null);
        Task GenerateTemplateAsync(string filePath, IProgress<ExcelProgressInfo>? progress = null);
        Task<string> ExtractFinancialContextAsync(string filePath, IProgress<ExcelProgressInfo>? progress = null);
        Task<BusinessContext> ExtractBusinessContextAsync(string filePath, IProgress<ExcelProgressInfo>? progress = null);
    }

    public class ExcelProgressInfo
    {
        public int Percent { get; }
        public string Message { get; }
        public DateTime Timestamp { get; }

        public ExcelProgressInfo(int percent, string message)
        {
            Percent = Math.Clamp(percent, 0, 100);
            Message = message;
            Timestamp = DateTime.Now;
        }
    }

    public class BusinessContext
    {
        public List<string> BusinessTypes { get; set; } = new();
        public List<EvaluatedBusinessModel> EvaluatedModels { get; set; } = new();
        public string Content { get; set; } = "";
    }

    public class EvaluatedBusinessModel
    {
        public string Category { get; set; } = "";
        public string Type { get; set; } = "";
        public string Description { get; set; } = "";
    }
}