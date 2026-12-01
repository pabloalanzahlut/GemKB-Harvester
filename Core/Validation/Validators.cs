using System;
using System.Collections.Generic;
using System.Linq;

namespace FinanzasPersonal.Core.Validation
{
    /// <summary>
    /// Resultado de validación con soporte para múltiples errores
    /// </summary>
    public class SimpleValidationResult
    {
        public bool IsValid { get; private set; }
        public List<string> Errors { get; private set; }

        public SimpleValidationResult()
        {
            IsValid = true;
            Errors = new List<string>();
        }

        public void AddError(string error)
        {
            IsValid = false;
            Errors.Add(error);
        }

        public string GetErrorMessage()
        {
            return string.Join("\n", Errors);
        }
    }

    /// <summary>
    /// Validador robusto para transacciones financieras
    /// </summary>
    public static class TransactionValidator
    {
        private const decimal MAX_TRANSACTION_AMOUNT = 1_000_000_000m; // 1 billón
        private const decimal MIN_TRANSACTION_AMOUNT = 0.01m;
        private const int MAX_NOTE_LENGTH = 500;
        private const int MAX_CATEGORY_LENGTH = 50;

        public static SimpleValidationResult ValidateAmount(decimal amount, bool isIncome)
        {
            var result = new SimpleValidationResult();

            if (amount < 0)
            {
                result.AddError("❌ El monto no puede ser negativo.");
            }

            if (amount == 0)
            {
                result.AddError("❌ El monto debe ser mayor a cero.");
            }

            if (amount < MIN_TRANSACTION_AMOUNT)
            {
                result.AddError($"❌ El monto mínimo es ${MIN_TRANSACTION_AMOUNT:F2}");
            }

            if (amount > MAX_TRANSACTION_AMOUNT)
            {
                result.AddError($"❌ El monto máximo es ${MAX_TRANSACTION_AMOUNT:N0}");
            }

            // Validar que tenga máximo 2 decimales
            if (Math.Round(amount, 2) != amount)
            {
                result.AddError("❌ El monto solo puede tener hasta 2 decimales.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateDescription(string description)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(description))
            {
                result.AddError("❌ La descripción no puede estar vacía.");
                return result;
            }

            if (description.Length > MAX_NOTE_LENGTH)
            {
                result.AddError($"❌ La descripción no puede exceder {MAX_NOTE_LENGTH} caracteres.");
            }

            // Validar caracteres peligrosos (SQL Injection básico)
            var dangerousChars = new[] { "<script", "javascript:", "onerror=", "<iframe" };
            if (dangerousChars.Any(dc => description.ToLower().Contains(dc)))
            {
                result.AddError("❌ La descripción contiene caracteres no permitidos.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateCategory(string category)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(category))
            {
                result.AddError("❌ La categoría no puede estar vacía.");
                return result;
            }

            if (category.Length > MAX_CATEGORY_LENGTH)
            {
                result.AddError($"❌ La categoría no puede exceder {MAX_CATEGORY_LENGTH} caracteres.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateDate(DateTime date)
        {
            var result = new SimpleValidationResult();

            if (date > DateTime.Now.AddDays(1))
            {
                result.AddError("❌ La fecha no puede ser futura.");
            }

            if (date < new DateTime(1900, 1, 1))
            {
                result.AddError("❌ La fecha no puede ser anterior a 1900.");
            }

            return result;
        }
    }

    /// <summary>
    /// Validador para archivos de contexto
    /// </summary>
    public static class FileValidator
    {
        private const long MAX_FILE_SIZE = 50 * 1024 * 1024; // 50 MB
        private static readonly string[] ALLOWED_EXTENSIONS = { ".pdf", ".csv", ".txt", ".json", ".xlsx" };

        public static SimpleValidationResult ValidateFile(string filePath)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(filePath))
            {
                result.AddError("❌ La ruta del archivo no puede estar vacía.");
                return result;
            }

            if (!System.IO.File.Exists(filePath))
            {
                result.AddError("❌ El archivo no existe.");
                return result;
            }

            // Validar extensión
            var extension = System.IO.Path.GetExtension(filePath).ToLower();
            if (!ALLOWED_EXTENSIONS.Contains(extension))
            {
                result.AddError($"❌ Extensión no permitida. Solo se permiten: {string.Join(", ", ALLOWED_EXTENSIONS)}");
            }

            // Validar tamaño
            var fileInfo = new System.IO.FileInfo(filePath);
            if (fileInfo.Length > MAX_FILE_SIZE)
            {
                result.AddError($"❌ El archivo excede el tamaño máximo de {MAX_FILE_SIZE / (1024 * 1024)} MB.");
            }

            if (fileInfo.Length == 0)
            {
                result.AddError("❌ El archivo está vacío.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateFileName(string fileName)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(fileName))
            {
                result.AddError("❌ El nombre del archivo no puede estar vacío.");
                return result;
            }

            // Validar caracteres peligrosos en nombre de archivo
            var invalidChars = System.IO.Path.GetInvalidFileNameChars();
            if (fileName.Any(c => invalidChars.Contains(c)))
            {
                result.AddError("❌ El nombre del archivo contiene caracteres no válidos.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateIntegrity(string filePath)
        {
            var result = new SimpleValidationResult();
            try
            {
                using var stream = System.IO.File.OpenRead(filePath);
            }
            catch (Exception)
            {
                result.AddError("❌ Error de integridad: El archivo está corrupto o bloqueado por otro proceso.");
            }
            return result;
        }
    }

    /// <summary>
    /// Validador para configuración
    /// </summary>
    public static class ConfigurationValidator
    {
        public static SimpleValidationResult ValidateEncryptionKey(string key)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(key))
            {
                result.AddError("❌ La clave de encriptación no puede estar vacía.");
                return result;
            }

            if (key.Length < 16)
            {
                result.AddError("❌ La clave de encriptación debe tener al menos 16 caracteres.");
            }

            if (key.Length > 256)
            {
                result.AddError("❌ La clave de encriptación no puede exceder 256 caracteres.");
            }

            // Advertir si es la clave por defecto
            if (key == "FINANZAS_PERSONAL_SECRET_2026" || key == "FINANZAS_DEFAULT_KEY_2026")
            {
                result.AddError("⚠️ ADVERTENCIA: Está usando la clave de encriptación por defecto. Cámbiela por seguridad.");
            }

            return result;
        }

        public static SimpleValidationResult ValidateConnectionString(string connectionString)
        {
            var result = new SimpleValidationResult();

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                result.AddError("❌ La cadena de conexión no puede estar vacía.");
                return result;
            }

            if (!connectionString.Contains("Database="))
            {
                result.AddError("❌ La cadena de conexión debe especificar una base de datos.");
            }

            return result;
        }
    }
}
