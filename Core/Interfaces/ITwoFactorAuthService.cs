using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para servicio de 2FA con TOTP - Enterprise Security
    /// </summary>
    public interface ITwoFactorAuthService
    {
        /// <summary>
        /// Genera un secreto TOTP para un usuario
        /// </summary>
        Task<TwoFactorSetupResult> GenerateSecretAsync(int userId, string username);

        /// <summary>
        /// Valida un código TOTP
        /// </summary>
        Task<bool> ValidateCodeAsync(int userId, string code);

        /// <summary>
        /// Habilita 2FA para un usuario después de validación inicial
        /// </summary>
        Task<bool> EnableAsync(int userId, string initialCode);

        /// <summary>
        /// Deshabilita 2FA para un usuario
        /// </summary>
        Task<bool> DisableAsync(int userId, string confirmationCode);

        /// <summary>
        /// Genera códigos de recuperación
        /// </summary>
        Task<IEnumerable<string>> GenerateRecoveryCodesAsync(int userId, int count = 10);

        /// <summary>
        /// Valida un código de recuperación
        /// </summary>
        Task<bool> ValidateRecoveryCodeAsync(int userId, string recoveryCode);

        /// <summary>
        /// Regenera secretos (en caso de rotación necesaria)
        /// </summary>
        Task RegenerateSecretAsync(int userId);

        /// <summary>
        /// Verifica si el usuario tiene 2FA habilitado
        /// </summary>
        Task<bool> IsEnabledAsync(int userId);

        /// <summary>
        /// Obtiene información del estado 2FA
        /// </summary>
        Task<TwoFactorStatus> GetStatusAsync(int userId);
    }

    /// <summary>
    /// Resultado de configuración de 2FA
    /// </summary>
    public class TwoFactorSetupResult
    {
        public string SecretKey { get; set; } = string.Empty;
        public string QrCodeUri { get; set; } = string.Empty;
        public string ManualEntryKey { get; set; } = string.Empty;
        public byte[]? QrCodeImage { get; set; }
        public string Issuer { get; set; } = "FinanzasPersonal";
        public string AccountName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Estado del 2FA para un usuario
    /// </summary>
    public class TwoFactorStatus
    {
        public bool IsEnabled { get; set; }
        public DateTime? EnabledAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public int RemainingRecoveryCodes { get; set; }
        public DateTime? SecretGeneratedAt { get; set; }
    }
}
