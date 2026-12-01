using System.Collections.Generic;
using System.Threading.Tasks;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface IAssetAllocationService
    {
        Task<List<PortfolioAsset>> GetAssetsAsync();
        Task AddAssetAsync(PortfolioAsset asset);
        Task DeleteAssetAsync(int id);
        PortfolioAnalysis AnalyzePortfolio(List<PortfolioAsset> assets);
    }
}
