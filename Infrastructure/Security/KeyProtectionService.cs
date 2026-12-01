using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using static System.Security.Cryptography.ProtectedData;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Infrastructure.Security
{
    /// <summary>
    /// Servicio de protección de claves con DPAPI - Enterprise Security
    /// Protege claves AES usando Windows Data Protection API
    /// </summary>
    public class KeyProtectionService : IKeyProtectionService
    {
        private readonly byte[] _entropy;

        public KeyProtectionService()
        {
            // Entropía única para esta aplicación
            _entropy = Encoding.UTF8.GetBytes("FinanzasPersonal-v1.0-Enterprise");
        }

        public Task<byte[]> GenerateAndProtectKeyAsync()
        {
            // Generar clave AES de 256 bits
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.GenerateKey();

            // Proteger con DPAPI
            var protectedKey = ProtectData(aes.Key);

            return Task.FromResult(protectedKey);
        }

        public Task<byte[]> UnprotectKeyAsync(byte[] protectedKey)
        {
            try
            {
                var unprotectedKey = UnprotectData(protectedKey);
                return Task.FromResult(unprotectedKey);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("No se pudo desproteger la clave. Posible corrupción de datos.", ex);
            }
        }

        public async Task<byte[]> RotateKeyAsync(byte[] oldProtectedKey)
        {
            // Generar nueva clave
            var newKey = await GenerateAndProtectKeyAsync();

            // Aquí se podría implementar re-encriptación de datos
            // Por ahora solo retornamos la nueva clave

            return newKey;
        }

        public Task<bool> ValidateKeyAsync(byte[] protectedKey)
        {
            try
            {
                var key = UnprotectData(protectedKey);
                // Validar que sea una clave AES válida (256 bits = 32 bytes)
                var isValid = key.Length == 32;
                CryptographicOperations.ZeroMemory(key);
                return Task.FromResult(isValid);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        public Task<KeyInfo> GetKeyInfoAsync(byte[] protectedKey)
        {
            try
            {
                var key = UnprotectData(protectedKey);
                var info = new KeyInfo
                {
                    KeySize = key.Length * 8,
                    Algorithm = "AES-256",
                    IsValid = key.Length == 32,
                    CreatedAt = DateTime.UtcNow // No podemos saber cuándo se creó realmente
                };
                CryptographicOperations.ZeroMemory(key);
                return Task.FromResult(info);
            }
            catch
            {
                return Task.FromResult(new KeyInfo
                {
                    IsValid = false,
                    Algorithm = "Unknown"
                });
            }
        }

        private byte[] ProtectData(byte[] data)
        {
            return ProtectedData.Protect(data, _entropy, DataProtectionScope.CurrentUser);
        }

        private byte[] UnprotectData(byte[] protectedData)
        {
            return ProtectedData.Unprotect(protectedData, _entropy, DataProtectionScope.CurrentUser);
        }
    }

    /// <summary>
    /// Servicio de encriptación enterprise con rotación de claves
    /// </summary>
    public class EnterpriseEncryptionService : IEnterpriseEncryptionService
    {
        private readonly IKeyProtectionService _keyProtection;
        private byte[]? _currentKey;
        private readonly string _keyStoragePath;
        private readonly object _keyLock = new();

        public EnterpriseEncryptionService(IKeyProtectionService keyProtection)
        {
            _keyProtection = keyProtection;
            _keyStoragePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FinanzasPersonal",
                "keys.dat");
        }

        public async Task<byte[]> EncryptAsync(byte[] data)
        {
            await EnsureKeyLoadedAsync();

            using var aes = Aes.Create();
            aes.Key = _currentKey!;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            var encryptedData = encryptor.TransformFinalBlock(data, 0, data.Length);

            // Combinar IV + datos encriptados
            var result = new byte[aes.IV.Length + encryptedData.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
            Buffer.BlockCopy(encryptedData, 0, result, aes.IV.Length, encryptedData.Length);

            return result;
        }

        public async Task<byte[]> DecryptAsync(byte[] encryptedData)
        {
            await EnsureKeyLoadedAsync();

            using var aes = Aes.Create();
            aes.Key = _currentKey!;

            // Extraer IV
            var iv = new byte[16];
            Buffer.BlockCopy(encryptedData, 0, iv, 0, 16);
            aes.IV = iv;

            // Extraer datos encriptados
            var data = new byte[encryptedData.Length - 16];
            Buffer.BlockCopy(encryptedData, 16, data, 0, data.Length);

            using var decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(data, 0, data.Length);
        }

        public async Task<string> EncryptTextAsync(string plainText)
        {
            var data = Encoding.UTF8.GetBytes(plainText);
            var encrypted = await EncryptAsync(data);
            return Convert.ToBase64String(encrypted);
        }

        public async Task<string> DecryptTextAsync(string cipherText)
        {
            var encrypted = Convert.FromBase64String(cipherText);
            var data = await DecryptAsync(encrypted);
            return Encoding.UTF8.GetString(data);
        }

        public Task<bool> NeedsKeyRotationAsync(TimeSpan maxAge)
        {
            // Por defecto, rotar cada 90 días
            var fileInfo = new FileInfo(_keyStoragePath);
            if (!fileInfo.Exists)
                return Task.FromResult(true);

            var age = DateTime.UtcNow - fileInfo.LastWriteTimeUtc;
            return Task.FromResult(age > maxAge);
        }

        public async Task RotateKeyAsync()
        {
            lock (_keyLock)
            {
                if (_currentKey != null)
                {
                    CryptographicOperations.ZeroMemory(_currentKey);
                }
            }

            // Generar nueva clave
            var newProtectedKey = await _keyProtection.GenerateAndProtectKeyAsync();
            await SaveKeyAsync(newProtectedKey);

            await EnsureKeyLoadedAsync();
        }

        private async Task EnsureKeyLoadedAsync()
        {
            if (_currentKey != null) return;

            lock (_keyLock)
            {
                if (_currentKey != null) return;
            }

            if (!File.Exists(_keyStoragePath))
            {
                // Generar nueva clave
                var protectedKey = await _keyProtection.GenerateAndProtectKeyAsync();
                await SaveKeyAsync(protectedKey);
            }

            var protectedKeyData = await File.ReadAllBytesAsync(_keyStoragePath);
            var key = await _keyProtection.UnprotectKeyAsync(protectedKeyData);

            lock (_keyLock)
            {
                _currentKey = key;
            }
        }

        private async Task SaveKeyAsync(byte[] protectedKey)
        {
            var directory = Path.GetDirectoryName(_keyStoragePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllBytesAsync(_keyStoragePath, protectedKey);
        }
    }
}
