using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FinanzasPersonal.Core.Interfaces;
using FinanzasPersonal.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using OtpNet;

namespace FinanzasPersonal.Infrastructure.Security
{
    /// <summary>
    /// Servicio de autenticación de dos factores con TOTP - Enterprise Security
    /// Implementa RFC 6238 (TOTP) compatible con Google Authenticator, Microsoft Authenticator, etc.
    /// </summary>
    public class TwoFactorAuthService : ITwoFactorAuthService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEncryptionService _encryptionService;
        private const int RecoveryCodeLength = 10;
        private const int RecoveryCodeCount = 10;

        public TwoFactorAuthService(IUnitOfWork unitOfWork, IEncryptionService encryptionService)
        {
            _unitOfWork = unitOfWork;
            _encryptionService = encryptionService;
        }

        public async Task<TwoFactorSetupResult> GenerateSecretAsync(int userId, string username)
        {
            // Generar secreto TOTP de 160 bits (20 bytes)
            var secretKey = KeyGeneration.GenerateRandomKey(20);
            var base32Secret = Base32Encoding.ToString(secretKey);

            // Guardar secreto encriptado
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                throw new InvalidOperationException($"Usuario {userId} no encontrado");

            user.TwoFactorSecret = _encryptionService.Encrypt(base32Secret);
            user.IsTwoFactorEnabled = false; // Se habilita después de validación
            await _unitOfWork.SaveChangesAsync();

            // Generar URI para QR code
            var issuer = Uri.EscapeDataString("FinanzasPersonal");
            var account = Uri.EscapeDataString(username);
            var qrCodeUri = $"otpauth://totp/{issuer}:{account}?secret={base32Secret}&issuer={issuer}&algorithm=SHA1&digits=6&period=30";

            return new TwoFactorSetupResult
            {
                SecretKey = base32Secret,
                QrCodeUri = qrCodeUri,
                ManualEntryKey = FormatSecretForManualEntry(base32Secret),
                AccountName = username,
                Issuer = "FinanzasPersonal"
            };
        }

        public async Task<bool> ValidateCodeAsync(int userId, string code)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user?.TwoFactorSecret == null)
                return false;

            var secret = _encryptionService.Decrypt(user.TwoFactorSecret);
            if (string.IsNullOrEmpty(secret) || secret.StartsWith("Error"))
                return false;

            var secretKey = Base32Encoding.ToBytes(secret);
            var totp = new Totp(secretKey);

            // Validar con ventana de 1 período antes/después (30 segundos cada uno)
            return totp.VerifyTotp(code, out _, new VerificationWindow(1, 1));
        }

        public async Task<bool> EnableAsync(int userId, string initialCode)
        {
            // Validar código antes de habilitar
            if (!await ValidateCodeAsync(userId, initialCode))
                return false;

            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                return false;

            user.IsTwoFactorEnabled = true;
            user.TwoFactorSecret = user.TwoFactorSecret; // Ya está guardado

            // Generar códigos de recuperación
            var recoveryCodes = await GenerateRecoveryCodesInternalAsync(userId);
            user.RecoveryCodesRemaining = recoveryCodes.Count;
            user.TwoFactorRecoveryCodes = _encryptionService.Encrypt(string.Join(",", recoveryCodes));

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DisableAsync(int userId, string confirmationCode)
        {
            // Validar código antes de deshabilitar
            if (!await ValidateCodeAsync(userId, confirmationCode))
                return false;

            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                return false;

            user.IsTwoFactorEnabled = false;
            user.TwoFactorSecret = null;
            user.TwoFactorRecoveryCodes = null;
            user.RecoveryCodesRemaining = 0;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<string>> GenerateRecoveryCodesAsync(int userId, int count = 10)
        {
            var codes = await GenerateRecoveryCodesInternalAsync(userId, count);

            // Guardar códigos encriptados
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user != null)
            {
                user.TwoFactorRecoveryCodes = _encryptionService.Encrypt(string.Join(",", codes));
                user.RecoveryCodesRemaining = codes.Count;
                await _unitOfWork.SaveChangesAsync();
            }

            return codes;
        }

        public async Task<bool> ValidateRecoveryCodeAsync(int userId, string recoveryCode)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user?.TwoFactorRecoveryCodes == null)
                return false;

            var encryptedCodes = user.TwoFactorRecoveryCodes;
            var decryptedCodes = _encryptionService.Decrypt(encryptedCodes);

            if (string.IsNullOrEmpty(decryptedCodes) || decryptedCodes.StartsWith("Error"))
                return false;

            var codes = decryptedCodes.Split(',').ToList();
            var normalizedCode = recoveryCode.Replace(" ", "").Replace("-", "").ToUpper();

            if (codes.Contains(normalizedCode))
            {
                // Remover código usado
                codes.Remove(normalizedCode);
                user.TwoFactorRecoveryCodes = _encryptionService.Encrypt(string.Join(",", codes));
                user.RecoveryCodesRemaining = codes.Count;
                await _unitOfWork.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task RegenerateSecretAsync(int userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                throw new InvalidOperationException($"Usuario {userId} no encontrado");

            // Generar nuevo secreto
            var secretKey = KeyGeneration.GenerateRandomKey(20);
            var base32Secret = Base32Encoding.ToString(secretKey);

            user.TwoFactorSecret = _encryptionService.Encrypt(base32Secret);

            // Si estaba habilitado, mantenerlo pero regenerar códigos de recuperación
            if (user.IsTwoFactorEnabled)
            {
                var recoveryCodes = await GenerateRecoveryCodesInternalAsync(userId);
                user.TwoFactorRecoveryCodes = _encryptionService.Encrypt(string.Join(",", recoveryCodes));
                user.RecoveryCodesRemaining = recoveryCodes.Count;
            }

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<bool> IsEnabledAsync(int userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            return user?.IsTwoFactorEnabled ?? false;
        }

        public async Task<TwoFactorStatus> GetStatusAsync(int userId)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null)
                return new TwoFactorStatus { IsEnabled = false };

            return new TwoFactorStatus
            {
                IsEnabled = user.IsTwoFactorEnabled,
                EnabledAt = user.IsTwoFactorEnabled ? user.UpdatedAt : null,
                LastUsedAt = null, // Podría trackearse si se desea
                RemainingRecoveryCodes = user.RecoveryCodesRemaining,
                SecretGeneratedAt = user.TwoFactorSecret != null ? user.CreatedAt : null
            };
        }

        private Task<List<string>> GenerateRecoveryCodesInternalAsync(int userId, int count = RecoveryCodeCount)
        {
            var codes = new List<string>();
            using var rng = RandomNumberGenerator.Create();

            for (int i = 0; i < count; i++)
            {
                var bytes = new byte[8];
                rng.GetBytes(bytes);
                var code = Convert.ToHexString(bytes).Substring(0, RecoveryCodeLength).ToUpper();
                // Formato: XXXX-XXXX-XX
                var formattedCode = $"{code.Substring(0, 4)}-{code.Substring(4, 4)}-{code.Substring(8, 2)}";
                codes.Add(formattedCode);
            }

            return Task.FromResult(codes);
        }

        private string FormatSecretForManualEntry(string base32Secret)
        {
            // Formatear en grupos de 4 caracteres para fácil entrada manual
            var groups = new List<string>();
            for (int i = 0; i < base32Secret.Length; i += 4)
            {
                var length = Math.Min(4, base32Secret.Length - i);
                groups.Add(base32Secret.Substring(i, length));
            }
            return string.Join(" ", groups);
        }
    }
}
