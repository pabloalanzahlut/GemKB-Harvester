using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ISearchService
    {
        Task<List<SearchResult>> SearchAsync(string query, string rootPath, CancellationToken cancellationToken);
    }
}