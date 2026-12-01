using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    public interface ILocalP2pService
    {
        Task<string> StartServerAsync();
        Task<string> SendDataAsync(string targetIp);
        string GetLocalIPAddress();
    }
}
