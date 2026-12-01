using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

namespace FinanzasPersonal.Core.Security
{
    public enum UserRole { Admin, User, Viewer }

    public class User
    {
        public string Username { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public string TwoFactorSecret { get; set; } = string.Empty;
    }

    public class SecurityService
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("FinanzasPersonal-Enterprise-Salt-2025");
        private const string KeyFileName = "master.key";
        private readonly string _keyPath;

        public SecurityService()
        {
            _keyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, KeyFileName);
        }

        // DPAPI: Protege la clave maestra usando credenciales de Windows del usuario actual
        public byte[] GetOrGenerateMasterKey()
        {
            if (File.Exists(_keyPath))
            {
                byte[] encrypted = File.ReadAllBytes(_keyPath);
                try
                {
                    return ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
                }
                catch
                {
                    // Fallback si cambia el usuario o máquina (en prod requeriría recuperación)
                    return GenerateNewKey();
                }
            }
            return GenerateNewKey();
        }

        private byte[] GenerateNewKey()
        {
            byte[] key = new byte[32]; // 256 bits
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(key);
            }
            byte[] encrypted = ProtectedData.Protect(key, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_keyPath, encrypted);
            return key;
        }

        // AES-256 Encryption
        public string Encrypt(string plainText)
        {
            byte[] key = GetOrGenerateMasterKey();
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();
                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                using (MemoryStream ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (StreamWriter sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public string Decrypt(string cipherText)
        {
            byte[] key = GetOrGenerateMasterKey();
            byte[] fullCipher = Convert.FromBase64String(cipherText);
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                byte[] iv = new byte[aes.BlockSize / 8];
                Array.Copy(fullCipher, 0, iv, 0, iv.Length);
                aes.IV = iv;
                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                using (MemoryStream ms = new MemoryStream(fullCipher, iv.Length, fullCipher.Length - iv.Length))
                using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (StreamReader sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        // RBAC Check
        public bool HasPermission(User user, string permission)
        {
            if (user.Role == UserRole.Admin) return true;
            if (user.Role == UserRole.User && permission != "SystemSettings") return true;
            if (user.Role == UserRole.Viewer && permission.StartsWith("View")) return true;
            return false;
        }
    }
}