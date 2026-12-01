using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using FinanzasPersonal.Models;

namespace FinanzasPersonal.Core.ErrorHandling
{
    /// <summary>
    /// Manejador centralizado de errores con retry logic y mensajes user-friendly
    /// </summary>
    public static class ErrorHandler
    {
        // =============================================
        // RETRY LOGIC
        // =============================================

        public static async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> operation,
            int maxAttempts = 3,
            int delayMilliseconds = 1000,
            string operationName = "Operación")
        {
            Exception lastException = null;

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex) when (IsRetryable(ex))
                {
                    lastException = ex;

                    if (attempt < maxAttempts)
                    {
                        LogRetry(operationName, attempt, maxAttempts, ex);
                        await Task.Delay(delayMilliseconds * attempt); // Exponential backoff
                    }
                }
                catch (Exception ex)
                {
                    // Non-retryable exceptions are thrown immediately
                    throw new OperationException(operationName, ex);
                }
            }

            throw new OperationException(
                $"{operationName} falló después de {maxAttempts} intentos", 
                lastException,
                operationName
            );
        }

        private static bool IsRetryable(Exception ex)
        {
            return ex is TimeoutException
                || ex is HttpRequestException
                || ex is IOException
                || (ex.InnerException != null && IsRetryable(ex.InnerException));
        }

        // =============================================
        // USER-FRIENDLY MESSAGES
        // =============================================

        public static string GetUserFriendlyMessage(Exception ex)
        {
            return ex switch
            {
                TimeoutException => 
                    "⏱️ La operación tardó demasiado tiempo.\n\nIntenta nuevamente o verifica tu conexión.",

                HttpRequestException httpEx when httpEx.Message.Contains("localhost:11434") =>
                    "🤖 No se pudo conectar con Ollama.\n\n" +
                    "Verifica que Ollama esté ejecutándose:\n" +
                    "1. Abre PowerShell\n" +
                    "2. Ejecuta: ollama serve\n" +
                    "3. Intenta nuevamente",

                HttpRequestException =>
                    "🌐 Error de conexión a internet.\n\n" +
                    "Verifica tu conexión y vuelve a intentarlo.",

                IOException ioEx when ioEx.Message.Contains("denied") =>
                    "🔒 Acceso denegado al archivo.\n\n" +
                    "Verifica que tienes permisos de lectura/escritura.\n" +
                    "Intenta ejecutar la aplicación como administrador.",

                IOException =>
                    "📁 Error al acceder al archivo.\n\n" +
                    "Verifica que el archivo exista y no esté en uso por otra aplicación.",

                UnauthorizedAccessException =>
                    "🚫 No tienes permisos suficientes.\n\n" +
                    "Ejecuta la aplicación como administrador.",

                FormatException =>
                    "⚠️ Formato de datos inválido.\n\n" +
                    "Verifica que los datos ingresados sean correctos.",

                ArgumentNullException argEx =>
                    $"❌ Dato requerido faltante: {argEx.ParamName}\n\n" +
                    "Por favor completa todos los campos obligatorios.",

                InvalidOperationException =>
                    "⚠️ Operación no válida en este momento.\n\n" +
                    "Verifica el estado de la aplicación e intenta nuevamente.",

                OperationException opEx =>
                    $"❌ Error en {opEx.OperationName}:\n\n{opEx.InnerException?.Message ?? opEx.Message}",

                _ =>
                    $"❌ Error inesperado:\n\n{ex.Message}\n\n" +
                    "Si el problema persiste, contacta al soporte."
            };
        }

        // =============================================
        // ERROR DISPLAY
        // =============================================

        public static void ShowError(Exception ex, string title = "Error")
        {
            var message = GetUserFriendlyMessage(ex);
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
            LogError(ex);
        }

        public static void ShowWarning(string message, string title = "Advertencia")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static void ShowInfo(string message, string title = "Información")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public static MessageBoxResult ShowConfirmation(string message, string title = "Confirmación")
        {
            return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        }

        // =============================================
        // LOGGING
        // =============================================

        private static void LogError(Exception ex)
        {
            try
            {
                var logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FinanzasPersonal",
                    "logs"
                );

                Directory.CreateDirectory(logPath);

                var logFile = Path.Combine(logPath, $"errors_{DateTime.Now:yyyyMMdd}.log");

                var logEntry = $@"
[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR
Type: {ex.GetType().Name}
Message: {ex.Message}
StackTrace: {ex.StackTrace}
{(ex.InnerException != null ? $"InnerException: {ex.InnerException.Message}" : "")}
----------------------------------------
";

                File.AppendAllText(logFile, logEntry);
            }
            catch
            {
                // Si falla el logging, no queremos interrumpir el flujo
            }
        }

        private static void LogRetry(string operationName, int attempt, int maxAttempts, Exception ex)
        {
            try
            {
                var logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FinanzasPersonal",
                    "logs"
                );

                Directory.CreateDirectory(logPath);

                var logFile = Path.Combine(logPath, $"retry_{DateTime.Now:yyyyMMdd}.log");

                var logEntry = $@"
[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] RETRY {attempt}/{maxAttempts}
Operation: {operationName}
Error: {ex.Message}
";

                File.AppendAllText(logFile, logEntry);
            }
            catch
            {
                // Si falla el logging, no queremos interrumpir el flujo
            }
        }

        // =============================================
        // VALIDATION ERROR HANDLING
        // =============================================

        public static void HandleValidationError(ValidationResult result)
        {
            if (result.IsValid)
                return;

            var message = "❌ Errores de validación:\n\n" + result.GetFormattedErrors();
            ShowWarning(message, "Validación");
        }

        // =============================================
        // ASYNC ERROR HANDLING
        // =============================================

        public static async Task<bool> TryExecuteAsync(
            Func<Task> operation,
            string successMessage = null,
            string errorTitle = "Error")
        {
            try
            {
                await operation();

                if (!string.IsNullOrEmpty(successMessage))
                {
                    ShowInfo(successMessage, "Éxito");
                }

                return true;
            }
            catch (Exception ex)
            {
                ShowError(ex, errorTitle);
                return false;
            }
        }

        public static async Task<(bool success, T result)> TryExecuteAsync<T>(
            Func<Task<T>> operation,
            string errorTitle = "Error")
        {
            try
            {
                var result = await operation();
                return (true, result);
            }
            catch (Exception ex)
            {
                ShowError(ex, errorTitle);
                return (false, default(T));
            }
        }

        // =============================================
        // SPECIFIC ERROR HANDLERS
        // =============================================

        public static void HandleDatabaseError(Exception ex)
        {
            var message = "💾 Error en la base de datos.\n\n";

            if (ex.Message.Contains("locked"))
            {
                message += "La base de datos está bloqueada por otra operación.\n" +
                          "Espera unos segundos e intenta nuevamente.";
            }
            else if (ex.Message.Contains("disk"))
            {
                message += "No hay suficiente espacio en disco.\n" +
                          "Libera espacio e intenta nuevamente.";
            }
            else
            {
                message += "Verifica que la base de datos no esté corrupta.\n" +
                          "Puedes intentar restaurar desde un backup.";
            }

            ShowError(new Exception(message, ex), "Error de Base de Datos");
        }

        public static void HandleFileProcessingError(Exception ex, string fileName)
        {
            var message = $"📄 Error procesando archivo: {fileName}\n\n";

            if (ex is UnauthorizedAccessException)
            {
                message += "No tienes permisos para acceder a este archivo.";
            }
            else if (ex is IOException ioEx && ioEx.Message.Contains("used by another process"))
            {
                message += "El archivo está siendo usado por otra aplicación.\n" +
                          "Cierra el archivo e intenta nuevamente.";
            }
            else
            {
                message += ex.Message;
            }

            ShowError(new Exception(message, ex), "Error de Archivo");
        }

        public static void HandleNetworkError(Exception ex)
        {
            var message = "🌐 Error de red.\n\n";

            if (ex is TimeoutException)
            {
                message += "La operación tardó demasiado tiempo.\n" +
                          "Verifica tu conexión a internet.";
            }
            else if (ex is HttpRequestException)
            {
                message += "No se pudo establecer conexión.\n" +
                          "Verifica que el servidor esté disponible.";
            }
            else
            {
                message += ex.Message;
            }

            ShowError(new Exception(message, ex), "Error de Red");
        }
    }

    // =============================================
    // CUSTOM EXCEPTIONS
    // =============================================

    public class OperationException : Exception
    {
        public string OperationName { get; }

        public OperationException(string operationName, Exception innerException)
            : base($"Error en operación: {operationName}", innerException)
        {
            OperationName = operationName;
        }

        public OperationException(string message, Exception innerException, string operationName)
            : base(message, innerException)
        {
            OperationName = operationName;
        }
    }

    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}