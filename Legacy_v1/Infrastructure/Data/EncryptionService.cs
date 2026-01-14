using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GemKBHarvester.Infrastructure.Data
{
    public interface IEncryptionService
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
    }

    public class EncryptionService : IEncryptionService
    {
        private readonly byte[] _entropy;

        public EncryptionService(string secret)
        {
            // Use the app secret as additional entropy.
            // This ensures that decryption requires BOTH:
            // 1. The physical machine/user credentials (DPAPI/TPM)
            // 2. The correct settings.json secret
            using var sha256 = SHA256.Create();
            _entropy = sha256.ComputeHash(Encoding.UTF8.GetBytes(secret));
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return string.Empty;

            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            // DPAPI: Encrypts using the user's credentials (often TPM backed)
            var cipherBytes = ProtectedData.Protect(plainBytes, _entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(cipherBytes);
        }

        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return string.Empty;

            try
            {
                var cipherBytes = Convert.FromBase64String(cipherText);
                var plainBytes = ProtectedData.Unprotect(cipherBytes, _entropy, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (CryptographicException)
            {
                // Returns empty if decryption fails (e.g. copied to wrong machine)
                return string.Empty;
            }
        }
    }
}
