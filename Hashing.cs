using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace FinanzasPersonal.Utils
{
    public static class Hashing
    {
        public static async Task<string> ComputeStringHashAsync(string input)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            using var ms = new MemoryStream(bytes);
            var hash = await sha256.ComputeHashAsync(ms);
            return Convert.ToHexString(hash).ToLower();
        }

        public static async Task<string> ComputeFileHashAsync(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return string.Empty;

            using var sha256 = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            var hash = await sha256.ComputeHashAsync(stream);
            return Convert.ToHexString(hash).ToLower();
        }
    }
}
