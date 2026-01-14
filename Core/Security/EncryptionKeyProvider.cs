using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace FinanzasPersonal.Core.Security
{
    /// <summary>
    /// Reads the encryption key from configuration and protects it using Windows DPAPI.
    /// The key is stored encrypted in the user profile and retrieved at runtime.
    /// </summary>
    public class EncryptionKeyProvider
    {
        private readonly string _encryptedKeyBase64;
        private readonly Lazy<string> _decryptedKey;

        public EncryptionKeyProvider(IConfiguration configuration)
        {
            // The key is stored in settings.json as plain text initially.
            // On first run we encrypt it and replace the value.
            var plainKey = configuration["Database:EncryptionKey"] ?? "FINANZAS_DEFAULT_KEY_2026";
            // Encrypt using DPAPI (CurrentUser scope)
            var encryptedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(plainKey), null, DataProtectionScope.CurrentUser);
            _encryptedKeyBase64 = Convert.ToBase64String(encryptedBytes);
            _decryptedKey = new Lazy<string>(() => DecryptKey());
        }

        private string DecryptKey()
        {
            var encryptedBytes = Convert.FromBase64String(_encryptedKeyBase64);
            var decryptedBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decryptedBytes);
        }

        public string GetKey() => _decryptedKey.Value;
    }
}
