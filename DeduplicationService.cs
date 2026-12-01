using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace FinanzasPersonal.Services
{
    public interface IDeduplicationService
    {
        string CalculateChecksum(string content);
        Task<bool> IsDuplicateAsync(string content);
    }

    public class DeduplicationService : IDeduplicationService
    {
        // En una implementación real, esto inyectaría el repositorio de KnowledgeBase
        // private readonly IKnowledgeRepository _repo;

        public string CalculateChecksum(string content)
        {
            if (string.IsNullOrEmpty(content)) return string.Empty;
            
            using (var md5 = MD5.Create())
            {
                var inputBytes = Encoding.UTF8.GetBytes(content);
                var hashBytes = md5.ComputeHash(inputBytes);
                return Convert.ToHexString(hashBytes);
            }
        }

        public async Task<bool> IsDuplicateAsync(string content)
        {
            var hash = CalculateChecksum(content);
            // Simulación: Consultar DB si el hash existe
            // return await _repo.ExistsHashAsync(hash);
            return await Task.FromResult(false); 
        }
    }
}