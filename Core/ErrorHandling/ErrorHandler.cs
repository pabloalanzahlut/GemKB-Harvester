using System;
using System.Threading.Tasks;
using Serilog;

namespace FinanzasPersonal.Core.ErrorHandling
{
    /// <summary>
    /// Categorías de errores para logging y manejo específico
    /// </summary>
    public enum ErrorCategory
    {
        Database,
        FileSystem,
        Network,
        Validation,
        Business,
        Security,
        Unknown
    }

    /// <summary>
    /// Excepción personalizada con categoría y contexto
    /// </summary>
    public class FinanzasException : Exception
    {
        public ErrorCategory Category { get; set; }
        public string UserMessage { get; set; }
        public bool IsRecoverable { get; set; }

        public FinanzasException(string message, ErrorCategory category, bool isRecoverable = true) 
            : base(message)
        {
            Category = category;
            UserMessage = message;
            IsRecoverable = isRecoverable;
        }

        public FinanzasException(string message, Exception innerException, ErrorCategory category, bool isRecoverable = true) 
            : base(message, innerException)
        {
            Category = category;
            UserMessage = message;
            IsRecoverable = isRecoverable;
        }
    }

    /// <summary>
    /// Manejador centralizado de errores con logging y retry logic
    /// </summary>
    public static class ErrorHandler
    {
        private const int MAX_RETRY_ATTEMPTS = 3;
        private const int RETRY_DELAY_MS = 1000;

        /// <summary>
        /// Ejecuta una acción con retry automático en caso de fallo
        /// </summary>
        public static async Task<T> ExecuteWithRetryAsync<T>(
            Func<Task<T>> action,
            int maxAttempts = MAX_RETRY_ATTEMPTS,
            string operationName = "Unknown Operation")
        {
            int attempt = 0;
            Exception? lastException = null;

            while (attempt < maxAttempts)
            {
                attempt++;
                try
                {
                    Log.Debug($"[{operationName}] Intento {attempt}/{maxAttempts}");
                    return await action();
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Log.Warning(ex, $"[{operationName}] Intento {attempt}/{maxAttempts} falló: {ex.Message}");

                    if (attempt < maxAttempts)
                    {
                        await Task.Delay(RETRY_DELAY_MS * attempt); // Backoff exponencial
                    }
                }
            }

            Log.Error(lastException, $"[{operationName}] Falló después de {maxAttempts} intentos");
            throw new FinanzasException(
                $"La operación '{operationName}' falló después de {maxAttempts} intentos.",
                lastException!,
                ErrorCategory.Unknown,
                isRecoverable: false
            );
        }

        /// <summary>
        /// Ejecuta una acción sin retry (para operaciones críticas)
        /// </summary>
        public static async Task<T> ExecuteSafeAsync<T>(
            Func<Task<T>> action,
            string operationName = "Unknown Operation",
            ErrorCategory category = ErrorCategory.Unknown)
        {
            try
            {
                Log.Debug($"[{operationName}] Iniciando operación");
                var result = await action();
                Log.Debug($"[{operationName}] Operación completada exitosamente");
                return result;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"[{operationName}] Error: {ex.Message}");
                throw new FinanzasException(
                    GetUserFriendlyMessage(ex, operationName),
                    ex,
                    category,
                    isRecoverable: IsRecoverableError(ex)
                );
            }
        }

        /// <summary>
        /// Convierte excepciones técnicas en mensajes user-friendly
        /// </summary>
        private static string GetUserFriendlyMessage(Exception ex, string operationName)
        {
            return ex switch
            {
                System.Data.SqlClient.SqlException sqlEx => 
                    "❌ Error de base de datos. Verifique que SQL Server LocalDB esté instalado y ejecutándose.",
                
                System.IO.IOException ioEx => 
                    "❌ Error de archivo. Verifique que tenga permisos de lectura/escritura.",
                
                System.Net.Http.HttpRequestException httpEx => 
                    "❌ Error de red. Verifique que Ollama esté ejecutándose en http://localhost:11434",
                
                UnauthorizedAccessException => 
                    "❌ Acceso denegado. Ejecute la aplicación como administrador.",
                
                OutOfMemoryException => 
                    "❌ Memoria insuficiente. Cierre otras aplicaciones e intente nuevamente.",
                
                TimeoutException => 
                    $"❌ La operación '{operationName}' tardó demasiado tiempo.",
                
                _ => $"❌ Error inesperado en '{operationName}': {ex.Message}"
            };
        }

        /// <summary>
        /// Determina si un error es recuperable
        /// </summary>
        private static bool IsRecoverableError(Exception ex)
        {
            return ex is not (OutOfMemoryException or StackOverflowException or AccessViolationException);
        }

        /// <summary>
        /// Registra un error en el log de auditoría
        /// </summary>
        public static void LogToAudit(Exception ex, string context)
        {
            var auditMessage = $"ERROR | {context} | {ex.GetType().Name} | {ex.Message}";
            Log.Error(ex, auditMessage);
        }

        /// <summary>
        /// Maneja un error de forma global (logs + notificación)
        /// </summary>
        public static void HandleError(Exception ex, string context)
        {
            Log.Error(ex, "Error en {Context}: {Message}", context, ex.Message);
            
            // Si es una excepción de nuestro negocio, usamos su mensaje amigable
            string message = ex is FinanzasException fx ? fx.UserMessage : GetUserFriendlyMessage(ex, context);
            
            // Intentar mostrar vía ToastService (si está en el hilo UI)
            try
            {
                FinanzasPersonal.Services.ToastService.ShowError(message);
            }
            catch
            {
                // Fallback a MessageBox si ToastService falla o no está en hilo UI
                System.Windows.MessageBox.Show(message, "Error en " + context, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// Extensiones para manejo de errores
    /// </summary>
    public static class ErrorHandlingExtensions
    {
        /// <summary>
        /// Ejecuta una acción y captura excepciones de forma segura
        /// </summary>
        public static bool TryExecute(this Action action, out Exception exception)
        {
            exception = null!;
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                exception = ex;
                Log.Error(ex, "Error en TryExecute");
                return false;
            }
        }

        /// <summary>
        /// Ejecuta una función y retorna un valor por defecto en caso de error
        /// </summary>
        public static T? ExecuteOrDefault<T>(this Func<T> func, T? defaultValue = default)
        {
            try
            {
                return func();
            }
            catch (Exception ex)
            {
                Log.Warning(ex, $"Error en ExecuteOrDefault, retornando valor por defecto: {defaultValue}");
                return defaultValue;
            }
        }
    }
}
