using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Services
{
    public interface IExcelService
    {
        Task<List<Transaction>> ImportDataAsync(string filePath);
        Task ExportDataAsync(string filePath, IEnumerable<Transaction> data);
    }
}