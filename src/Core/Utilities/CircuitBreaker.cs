using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace KdpMasterSuite.Core.Utilities
{
    /// <summary>
    /// Estados del Circuit Breaker
    /// </summary>
    public enum CircuitState
    {
        Closed,    // Funcionamiento normal
        Open,      // Circuito abierto, rechazando llamadas
        HalfOpen   // Probando si el servicio se recuperó
    }

    /// <summary>
    /// Circuit Breaker pattern para servicios externos (IA APIs)
    /// - 5 fallos consecutivos → abre circuito
    /// - 5 minutos de espera → pasa a HalfOpen
       /// - 1 éxito en HalfOpen → cierra circuito
    /// - Logs de auditoría en audit.log
    /// </summary>
    public sealed class CircuitBreaker : IDisposable
    {
        private readonly ILogger<CircuitBreaker> _logger;
        private readonly string _name;
        private readonly int _failureThreshold;
        private readonly TimeSpan _openDuration;
        private readonly string _auditLogPath;

        private CircuitState _state = CircuitState.Closed;
        private int _failureCount = 0;
        private int _successCount = 0;
        private DateTime _lastFailureTime = DateTime.MinValue;
        private DateTime _lastStateChange = DateTime.UtcNow;
        private readonly object _lock = new();

        public CircuitState State => _state;
        public int FailureCount => _failureCount;
        public DateTime LastFailureTime => _lastFailureTime;
        public TimeSpan TimeInCurrentState => DateTime.UtcNow - _lastStateChange;

        public event EventHandler<CircuitStateChangedEventArgs>? StateChanged;
        public event EventHandler<CircuitFailureEventArgs>? FailureRecorded;

        public CircuitBreaker(
            string name,
            ILogger<CircuitBreaker> logger,
            int failureThreshold = 5,
            int openDurationSeconds = 300, // 5 minutos
            string? auditLogPath = null)
        {
            _name = name ?? throw new ArgumentNullException(nameof(name));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _failureThreshold = failureThreshold;
            _openDuration = TimeSpan.FromSeconds(openDurationSeconds);
            _auditLogPath = auditLogPath ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KdpMasterSuite",
                "logs",
                "audit.log");

            EnsureAuditDirectory();
            LogAudit("CircuitBreaker initialized", new { Name = _name, Threshold = _failureThreshold, OpenDuration = openDurationSeconds });
        }

        /// <summary>
        /// Ejecuta una acción protegida por el circuit breaker
        /// </summary>
        public T Execute<T>(Func<T> action)
        {
            if (!CanExecute())
            {
                throw new CircuitBreakerOpenException(
                    $"Circuit breaker '{_name}' está ABIERTO. Último fallo: {_lastFailureTime:yyyy-MM-dd HH:mm:ss}. " +
                    $"Reintentar después de {_openDuration.TotalMinutes} minutos.");
            }

            try
            {
                var result = action();
                RecordSuccess();
                return result;
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
                throw;
            }
        }

        /// <summary>
        /// Ejecuta una acción asíncrona protegida por el circuit breaker
        /// </summary>
        public async Task<T> ExecuteAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
        {
            if (!CanExecute())
            {
                throw new CircuitBreakerOpenException(
                    $"Circuit breaker '{_name}' está ABIERTO. Último fallo: {_lastFailureTime:yyyy-MM-dd HH:mm:ss}. " +
                    $"Reintentar después de {_openDuration.TotalMinutes} minutos.");
            }

            try
            {
                var result = await action();
                RecordSuccess();
                return result;
            }
            catch (OperationCanceledException)
            {
                throw; // No contar cancelaciones como fallos
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
                throw;
            }
        }

        /// <summary>
        /// Verifica si se puede ejecutar la acción
        /// </summary>
        private bool CanExecute()
        {
            lock (_lock)
            {
                switch (_state)
                {
                    case CircuitState.Closed:
                        return true;

                    case CircuitState.Open:
                        if (DateTime.UtcNow - _lastFailureTime >= _openDuration)
                        {
                            TransitionTo(CircuitState.HalfOpen);
                            return true;
                        }
                        return false;

                    case CircuitState.HalfOpen:
                        return true;

                    default:
                        return false;
                }
            }
        }

        /// <summary>
        /// Registra un fallo
        /// </summary>
        private void RecordFailure(Exception exception)
        {
            lock (_lock)
            {
                _failureCount++;
                _lastFailureTime = DateTime.UtcNow;
                _successCount = 0;

                var failureData = new
                {
                    FailureCount = _failureCount,
                    Exception = exception.GetType().Name,
                    Message = exception.Message,
                    Timestamp = DateTime.UtcNow
                };

                LogAudit("Failure recorded", failureData);
                _logger.LogWarning("Circuit breaker '{Name}': Fallo #{FailureCount} - {Exception}", 
                    _name, _failureCount, exception.GetType().Name);

                FailureRecorded?.Invoke(this, new CircuitFailureEventArgs
                {
                    FailureCount = _failureCount,
                    Exception = exception,
                    Timestamp = DateTime.UtcNow
                });

                if (_state == CircuitState.HalfOpen)
                {
                    // Fallo en HalfOpen, volver a Open
                    TransitionTo(CircuitState.Open);
                }
                else if (_failureCount >= _failureThreshold && _state == CircuitState.Closed)
                {
                    // Alcanzado umbral de fallos
                    TransitionTo(CircuitState.Open);
                }
            }
        }

        /// <summary>
        /// Registra un éxito
        /// </summary>
        private void RecordSuccess()
        {
            lock (_lock)
            {
                if (_state == CircuitState.HalfOpen)
                {
                    _successCount++;
                    
                    if (_successCount >= 1) // Solo 1 éxito necesario para cerrar
                    {
                        _logger.LogInformation("Circuit breaker '{Name}': Éxito en HalfOpen, cerrando circuito", _name);
                        TransitionTo(CircuitState.Closed);
                        _failureCount = 0;
                        _successCount = 0;
                    }
                }
                else if (_state == CircuitState.Closed && _failureCount > 0)
                {
                    // Resetear contador de fallos en estado cerrado
                    _failureCount = 0;
                    LogAudit("Failure count reset after success", new { Timestamp = DateTime.UtcNow });
                }
            }
        }

        /// <summary>
        /// Transiciona a un nuevo estado
        /// </summary>
        private void TransitionTo(CircuitState newState)
        {
            var oldState = _state;
            _state = newState;
            _lastStateChange = DateTime.UtcNow;

            var transitionData = new
            {
                From = oldState.ToString(),
                To = newState.ToString(),
                Timestamp = DateTime.UtcNow,
                FailureCount = _failureCount
            };

            LogAudit("State transition", transitionData);
            _logger.LogInformation("Circuit breaker '{Name}': {OldState} → {NewState}", 
                _name, oldState, newState);

            StateChanged?.Invoke(this, new CircuitStateChangedEventArgs
            {
                OldState = oldState,
                NewState = newState,
                Timestamp = DateTime.UtcNow,
                FailureCount = _failureCount
            });
        }

        /// <summary>
        /// Forza la apertura del circuito (para mantenimiento)
        /// </summary>
        public void ForceOpen()
        {
            lock (_lock)
            {
                TransitionTo(CircuitState.Open);
                _lastFailureTime = DateTime.UtcNow;
            }
        }

        /// <summary>
        /// Forza el cierre del circuito (después de reparación manual)
        /// </summary>
        public void ForceClose()
        {
            lock (_lock)
            {
                TransitionTo(CircuitState.Closed);
                _failureCount = 0;
                _successCount = 0;
            }
        }

        /// <summary>
        /// Obtiene el estado actual para la UI
        /// </summary>
        public CircuitBreakerStatus GetStatus()
        {
            lock (_lock)
            {
                TimeSpan? timeUntilRetry = null;
                if (_state == CircuitState.Open)
                {
                    var elapsed = DateTime.UtcNow - _lastFailureTime;
                    if (elapsed < _openDuration)
                    {
                        timeUntilRetry = _openDuration - elapsed;
                    }
                }

                return new CircuitBreakerStatus
                {
                    Name = _name,
                    State = _state,
                    FailureCount = _failureCount,
                    LastFailureTime = _lastFailureTime,
                    TimeInCurrentState = TimeInCurrentState,
                    TimeUntilRetry = timeUntilRetry,
                    IsHealthy = _state == CircuitState.Closed
                };
            }
        }

        /// <summary>
        /// Escribe en el log de auditoría
        /// </summary>
        private void LogAudit(string eventType, object data)
        {
            try
            {
                var entry = new
                {
                    Timestamp = DateTime.UtcNow.ToString("O"),
                    CircuitName = _name,
                    Event = eventType,
                    State = _state.ToString(),
                    Data = data
                };

                var json = JsonSerializer.Serialize(entry);
                File.AppendAllText(_auditLogPath, json + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error escribiendo en audit.log");
            }
        }

        private void EnsureAuditDirectory()
        {
            try
            {
                var dir = Path.GetDirectoryName(_auditLogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creando directorio de auditoría");
            }
        }

        public void Dispose()
        {
            // Cleanup si es necesario
        }
    }

    /// <summary>
    /// Excepción lanzada cuando el circuit breaker está abierto
    /// </summary>
    public class CircuitBreakerOpenException : Exception
    {
        public CircuitBreakerOpenException(string message) : base(message) { }
    }

    /// <summary>
    /// Estado del circuit breaker para la UI
    /// </summary>
    public class CircuitBreakerStatus
    {
        public string Name { get; set; } = string.Empty;
        public CircuitState State { get; set; }
        public int FailureCount { get; set; }
        public DateTime LastFailureTime { get; set; }
        public TimeSpan TimeInCurrentState { get; set; }
        public TimeSpan? TimeUntilRetry { get; set; }
        public bool IsHealthy { get; set; }

        public string StateDisplay => State switch
        {
            CircuitState.Closed => "Funcionando",
            CircuitState.Open => "En pausa",
            CircuitState.HalfOpen => "Verificando",
            _ => "Desconocido"
        };

        public string StateColor => State switch
        {
            CircuitState.Closed => "#10b981", // Green
            CircuitState.Open => "#ef4444",   // Red
            CircuitState.HalfOpen => "#f59e0b", // Amber
            _ => "#6b7280" // Gray
        };
    }

    /// <summary>
    /// Argumentos para evento de cambio de estado
    /// </summary>
    public class CircuitStateChangedEventArgs : EventArgs
    {
        public CircuitState OldState { get; set; }
        public CircuitState NewState { get; set; }
        public DateTime Timestamp { get; set; }
        public int FailureCount { get; set; }
    }

    /// <summary>
    /// Argumentos para evento de fallo
    /// </summary>
    public class CircuitFailureEventArgs : EventArgs
    {
        public int FailureCount { get; set; }
        public Exception Exception { get; set; } = null!;
        public DateTime Timestamp { get; set; }
    }
}
