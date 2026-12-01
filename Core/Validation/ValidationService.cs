using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FinanzasPersonal.Core.Models;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.Validation
{
    /// <summary>
    /// Servicio de validación centralizado para toda la aplicación
    /// </summary>
    public static class ValidationService
    {
        // =============================================
        // TRANSACTION VALIDATION
        // =============================================

        public static ValidationResult ValidateTransaction(
            string description, 
            decimal amount, 
            string category, 
            bool isIncome)
        {
            var errors = new List<string>();

            // Validar descripción
            if (string.IsNullOrWhiteSpace(description))
                errors.Add("La descripción es obligatoria");
            else if (description.Length < 3)
                errors.Add("La descripción debe tener al menos 3 caracteres");
            else if (description.Length > 500)
                errors.Add("La descripción no puede exceder 500 caracteres");
            else if (ContainsSqlInjectionPattern(description))
                errors.Add("La descripción contiene caracteres no permitidos");

            // Validar monto
            if (amount <= 0)
                errors.Add("El monto debe ser mayor a 0");
            else if (amount > 1_000_000m)
                errors.Add("El monto no puede exceder €1,000,000");
            else if (HasMoreThan2Decimals(amount))
                errors.Add("El monto no puede tener más de 2 decimales");

            // Validar categoría
            if (string.IsNullOrWhiteSpace(category))
                errors.Add("La categoría es obligatoria");
            else if (!IsValidCategory(category))
                errors.Add("Categoría no válida");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        private static bool HasMoreThan2Decimals(decimal value)
        {
            var rounded = Math.Round(value, 2);
            return Math.Abs(value - rounded) > 0.0001m;
        }

        private static bool IsValidCategory(string category)
        {
            var validCategories = new[]
            {
                "Alimentación", "Transporte", "Vivienda", 
                "Entretenimiento", "Salud", "Educación", 
                "Inversiones", "Ahorros", "Otros"
            };
            return validCategories.Contains(category, StringComparer.OrdinalIgnoreCase);
        }

        // =============================================
        // FILE VALIDATION
        // =============================================

        public static ValidationResult ValidateFile(string filePath)
        {
            var errors = new List<string>();

            // Verificar que existe
            if (!File.Exists(filePath))
            {
                errors.Add("El archivo no existe");
                return new ValidationResult { IsValid = false, Errors = errors };
            }

            // Verificar extensión
            var extension = Path.GetExtension(filePath).ToLower();
            var allowedExtensions = new[] { ".pdf", ".csv", ".txt", ".xlsx", ".json" };
            
            if (!allowedExtensions.Contains(extension))
                errors.Add($"Tipo de archivo no soportado: {extension}");

            // Verificar tamaño (máximo 50 MB)
            var fileInfo = new FileInfo(filePath);
            const long maxSizeBytes = 50 * 1024 * 1024; // 50 MB
            
            if (fileInfo.Length == 0)
                errors.Add("El archivo está vacío");
            else if (fileInfo.Length > maxSizeBytes)
                errors.Add($"El archivo excede el tamaño máximo (50 MB). Tamaño actual: {fileInfo.Length / 1024 / 1024} MB");

            // Verificar nombre de archivo
            var fileName = Path.GetFileName(filePath);
            if (ContainsInvalidFileNameChars(fileName))
                errors.Add("El nombre del archivo contiene caracteres no permitidos");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        private static bool ContainsInvalidFileNameChars(string fileName)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            return fileName.Any(c => invalidChars.Contains(c));
        }

        // =============================================
        // YOUTUBE URL VALIDATION
        // =============================================

        public static ValidationResult ValidateYouTubeUrl(string url)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(url))
            {
                errors.Add("La URL es obligatoria");
                return new ValidationResult { IsValid = false, Errors = errors };
            }

            // Patterns válidos de YouTube
            var patterns = new[]
            {
                @"^https?://(www\.)?youtube\.com/watch\?v=[\w-]{11}",
                @"^https?://(www\.)?youtu\.be/[\w-]{11}",
                @"^https?://(www\.)?youtube\.com/embed/[\w-]{11}",
                @"^https?://(www\.)?youtube\.com/v/[\w-]{11}"
            };

            var isValid = patterns.Any(pattern => Regex.IsMatch(url, pattern));

            if (!isValid)
                errors.Add("URL de YouTube inválida. Formato esperado: https://www.youtube.com/watch?v=VIDEO_ID");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        // =============================================
        // TEXT INPUT VALIDATION
        // =============================================

        public static ValidationResult ValidateTextInput(
            string input, 
            int minLength = 1, 
            int maxLength = 1000,
            bool allowSpecialChars = false)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(input))
            {
                errors.Add("El texto no puede estar vacío");
                return new ValidationResult { IsValid = false, Errors = errors };
            }

            if (input.Length < minLength)
                errors.Add($"El texto debe tener al menos {minLength} caracteres");

            if (input.Length > maxLength)
                errors.Add($"El texto no puede exceder {maxLength} caracteres");

            if (!allowSpecialChars && ContainsSqlInjectionPattern(input))
                errors.Add("El texto contiene caracteres no permitidos");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        // =============================================
        // SECURITY VALIDATION
        // =============================================

        private static bool ContainsSqlInjectionPattern(string input)
        {
            var dangerousPatterns = new[]
            {
                @"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|CREATE|ALTER|EXEC|EXECUTE)\b)",
                @"(--|;|\/\*|\*\/)",
                @"('(\s)*OR(\s)*')",
                @"(<script|javascript:)",
            };

            return dangerousPatterns.Any(pattern => 
                Regex.IsMatch(input, pattern, RegexOptions.IgnoreCase));
        }

        // =============================================
        // DATE VALIDATION
        // =============================================

        public static ValidationResult ValidateDate(DateTime date)
        {
            var errors = new List<string>();

            // No permitir fechas futuras
            if (date > DateTime.Now)
                errors.Add("La fecha no puede ser futura");

            // No permitir fechas muy antiguas (antes de 1900)
            if (date.Year < 1900)
                errors.Add("La fecha no puede ser anterior a 1900");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        // =============================================
        // AMOUNT VALIDATION (Specific)
        // =============================================

        public static ValidationResult ValidateAmount(
            decimal amount, 
            decimal minAmount = 0.01m, 
            decimal maxAmount = 1_000_000m)
        {
            var errors = new List<string>();

            // decimal no tiene NaN o Infinity como double, pero mantenemos la estructura
            if (amount < minAmount)
                errors.Add($"El monto debe ser al menos €{minAmount:N2}");
            else if (amount > maxAmount)
                errors.Add($"El monto no puede exceder €{maxAmount:N2}");
            else if (HasMoreThan2Decimals(amount))
                errors.Add("El monto no puede tener más de 2 decimales");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        // =============================================
        // CONFIGURATION VALIDATION
        // =============================================

        public static ValidationResult ValidateOllamaUrl(string url)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(url))
            {
                errors.Add("La URL de Ollama es obligatoria");
                return new ValidationResult { IsValid = false, Errors = errors };
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                errors.Add("URL inválida");
            else if (uri.Scheme != "http" && uri.Scheme != "https")
                errors.Add("La URL debe comenzar con http:// o https://");

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }

        // =============================================
        // BATCH VALIDATION
        // =============================================

        public static ValidationResult ValidateTransactionBatch(IEnumerable<Transaction> transactions)
        {
            var errors = new List<string>();
            var index = 0;

            foreach (var transaction in transactions)
            {
                // Asumiendo que Transaction tiene las propiedades necesarias.
                // Si IsIncome no existe en el modelo, se puede pasar un valor por defecto o ajustar.
                // Aquí asumimos que el modelo Transaction es compatible.
                var result = ValidateTransaction(
                    transaction.Description,
                    transaction.Amount,
                    transaction.Category,
                    // Si Transaction no tiene IsIncome, usar false o lógica de negocio
                    // transaction.IsIncome 
                    true // Placeholder si IsIncome no existe, ajustar según modelo real
                );

                if (!result.IsValid)
                {
                    errors.Add($"Transacción {index + 1}: {result.GetErrorMessage()}");
                }

                index++;
            }

            return new ValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors
            };
        }
    }

}
