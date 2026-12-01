using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using FinanzasPersonal.Core.Interfaces;

namespace FinanzasPersonal.Services
{
    /// <summary>
    /// Servicio de encriptación AES-256-GCM para almacenamiento seguro de API keys.
    /// Proporciona cifrado autenticado con datos asociados (AEAD).
    /// </summary>
    /// <remarks>
    /// Utiliza el algoritmo AES en modo GCM que proporciona tanto confidencialidad como autenticación.
    /// El formato de salida es: [Nonce 12 bytes] + [Texto cifrado] + [Tag 16 bytes].
    /// </remarks>
    public class EncryptionService : IEncryptionService
    {
        private readonly byte[] _key;
        private const int NonceSize = 12; // 96 bits para GCM
        private const int TagSize = 16;   // 128 bits para GCM

        /// <summary>
        /// Inicializa una nueva instancia del servicio de encriptación.
        /// </summary>
        /// <param name="secret">Secreto base para derivar la clave de encriptación.</param>
        /// <exception cref="ArgumentException">Se lanza cuando secret es null o vacío.</exception>
        public EncryptionService(string secret)
        {
            if (string.IsNullOrEmpty(secret))
                throw new ArgumentException("Secret cannot be null or empty", nameof(secret));
                
            // Derive a 256-bit key from the secret using SHA256
            using var sha256 = SHA256.Create();
            _key = sha256.ComputeHash(Encoding.UTF8.GetBytes(secret));
        }

        /// <summary>
        /// Encrypts plaintext using AES-256-GCM
        /// Format: [Nonce (12 bytes)] + [Ciphertext] + [Tag (16 bytes)]
        /// </summary>
        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return string.Empty;

            // Generate random nonce
            byte[] nonce = new byte[NonceSize];
            RandomNumberGenerator.Fill(nonce);

            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            byte[] cipherBytes = new byte[plainBytes.Length];
            byte[] tag = new byte[TagSize];

            // Perform AES-256-GCM encryption
            using (var aes = new AesGcm(_key, TagSize))
            {
                aes.Encrypt(nonce, plainBytes, cipherBytes, tag);
            }

            // Combine: nonce + ciphertext + tag
            byte[] result = new byte[NonceSize + cipherBytes.Length + TagSize];
            Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
            Buffer.BlockCopy(cipherBytes, 0, result, NonceSize, cipherBytes.Length);
            Buffer.BlockCopy(tag, 0, result, NonceSize + cipherBytes.Length, TagSize);

            return Convert.ToBase64String(result);
        }

        /// <summary>
        /// Decrypts ciphertext using AES-256-GCM
        /// </summary>
        public string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return string.Empty;

            try
            {
                byte[] cipherBytes = Convert.FromBase64String(cipherText);

                // Validate minimum size
                if (cipherBytes.Length < NonceSize + TagSize)
                    return "Error: Invalid ciphertext";

                // Extract components
                byte[] nonce = new byte[NonceSize];
                byte[] tag = new byte[TagSize];
                int cipherLength = cipherBytes.Length - NonceSize - TagSize;
                byte[] cipher = new byte[cipherLength];

                Buffer.BlockCopy(cipherBytes, 0, nonce, 0, NonceSize);
                Buffer.BlockCopy(cipherBytes, NonceSize, cipher, 0, cipherLength);
                Buffer.BlockCopy(cipherBytes, NonceSize + cipherLength, tag, 0, TagSize);

                byte[] plainBytes = new byte[cipherLength];

                // Perform AES-256-GCM decryption
                using (var aes = new AesGcm(_key, TagSize))
                {
                    aes.Decrypt(nonce, cipher, tag, plainBytes);
                }

                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (CryptographicException)
            {
                return "Error: Decryption failed - data may be tampered";
            }
            catch
            {
                return "Error: Invalid ciphertext format";
            }
        }

        /// <summary>
        /// Securely generates a random encryption key
        /// </summary>
        public static string GenerateSecureKey()
        {
            byte[] key = new byte[32]; // 256 bits
            RandomNumberGenerator.Fill(key);
            return Convert.ToBase64String(key);
        }
    }
}
