using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IBankImportService
    {
        Task<List<Transaction>> ImportFileAsync(string filePath);
    }
}
