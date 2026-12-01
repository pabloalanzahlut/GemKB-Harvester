using System;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para protección de claves AES con DPAPI - Enterprise Security
    /// </summary>
    public interface IKeyProtectionService
    {
        /// <summary>
        /// Genera y protege una nueva clave AES
        /// </summary>
        Task<byte[]> GenerateAndProtectKeyAsync();

        /// <summary>
        /// Desprotege una clave almacenada
        /// </summary>
        Task<byte[]> UnprotectKeyAsync(byte[] protectedKey);

        /// <summary>
        /// Rota la clave actual generando una nueva
        /// </summary>
        Task<byte[]> RotateKeyAsync(byte[] oldProtectedKey);

        /// <summary>
        /// Valida la integridad de una clave protegida
        /// </summary>
        Task<bool> ValidateKeyAsync(byte[] protectedKey);

        /// <summary>
        /// Obtiene información de la clave (sin revelar la clave)
        /// </summary>
        Task<KeyInfo> GetKeyInfoAsync(byte[] protectedKey);
    }

    /// <summary>
    /// Información de la clave de seguridad
    /// </summary>
    public class KeyInfo
    {
        public DateTime CreatedAt { get; set; }
        public DateTime? LastRotatedAt { get; set; }
        public int KeySize { get; set; }
        public string Algorithm { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public TimeSpan Age => DateTime.UtcNow - CreatedAt;
    }

    /// <summary>
    /// Interfaz para encriptación enterprise con rotación de claves
    /// </summary>
    public interface IEnterpriseEncryptionService
    {
        /// <summary>
        /// Encripta datos con la clave actual
        /// </summary>
        Task<byte[]> EncryptAsync(byte[] data);

        /// <summary>
        /// Desencripta datos con la clave almacenada
        /// </summary>
        Task<byte[]> DecryptAsync(byte[] encryptedData);

        /// <summary>
        /// Encripta texto
        /// </summary>
        Task<string> EncryptTextAsync(string plainText);

        /// <summary>
        /// Desencripta texto
        /// </summary>
        Task<string> DecryptTextAsync(string cipherText);

        /// <summary>
        /// Indica si se requiere rotación de clave
        /// </summary>
        Task<bool> NeedsKeyRotationAsync(TimeSpan maxAge);

        /// <summary>
        /// Realiza la rotación de clave
        /// </summary>
        Task RotateKeyAsync();
    }
}
