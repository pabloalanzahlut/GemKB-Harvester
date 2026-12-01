using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IExcelImporter
    {
        Task<ImportResult> ImportFromCsvAsync(string filePath);
        Task<ImportResult> ImportFromExcelAsync(string filePath);
    }
}