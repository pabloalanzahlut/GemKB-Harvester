using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using FinanzasPersonal.Models;
using System.Collections.Generic;

namespace FinanzasPersonal.Mobile.Services
{
    public class SecureSyncService
    {
        private readonly string _key = "FinanzasPersonal_SecretKey_2025!"; // In prod: Use KeyStore/Keychain

        public async Task<string> ExportEncryptedDataAsync(List<Transaction> transactions)
        {
            var json = JsonSerializer.Serialize(transactions);
            return await EncryptAsync(json);
        }

        public async Task<List<Transaction>> ImportEncryptedDataAsync(string encryptedData)
        {
            var json = await DecryptAsync(encryptedData);
            return JsonSerializer.Deserialize<List<Transaction>>(json) ?? new List<Transaction>();
        }

        private async Task<string> EncryptAsync(string plainText)
        {
            using var aes = Aes.Create();
            var key = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(_key));
            aes.Key = key;
            aes.GenerateIV();

            var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream();
            ms.Write(aes.IV, 0, aes.IV.Length);
            
            using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
            using (var sw = new StreamWriter(cs))
            {
                await sw.WriteAsync(plainText);
            }

            return Convert.ToBase64String(ms.ToArray());
        }

        private async Task<string> DecryptAsync(string cipherText)
        {
            var fullCipher = Convert.FromBase64String(cipherText);
            using var aes = Aes.Create();
            var key = SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(_key));
            aes.Key = key;

            var iv = new byte[aes.BlockSize / 8];
            Array.Copy(fullCipher, 0, iv, 0, iv.Length);
            aes.IV = iv;

            var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream(fullCipher, iv.Length, fullCipher.Length - iv.Length);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs);

            return await sr.ReadToEndAsync();
        }
    }
}