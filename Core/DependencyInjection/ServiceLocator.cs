using System;
using Microsoft.Extensions.DependencyInjection;

namespace FinanzasPersonal.Core.DependencyInjection
{
    /// <summary>
    /// Service Locator Pattern - Acceso global al contenedor de servicios.
    /// 
    /// ⚠️ NOTA: Este patrón debe usarse con moderación.
    /// Preferir inyección de dependencias directa cuando sea posible.
    /// Usar ServiceLocator solo cuando la inyección no sea viable (ej: en code-behind de views).
    /// </summary>
    public static class ServiceLocator
    {
        private static IServiceProvider? _serviceProvider;
        private static readonly object _lock = new();

        /// <summary>
        /// Indica si el ServiceLocator ha sido inicializado.
        /// </summary>
        public static bool IsInitialized => _serviceProvider != null;

        /// <summary>
        /// Inicializa el ServiceLocator con el ServiceProvider configurado.
        /// Debe llamarse una sola vez al inicio de la aplicación.
        /// </summary>
        public static void Initialize(IServiceProvider serviceProvider)
        {
            lock (_lock)
            {
                if (_serviceProvider != null)
                {
                    throw new InvalidOperationException(
                        "ServiceLocator has already been initialized. " +
                        "Initialize should only be called once at application startup.");
                }

                _serviceProvider = serviceProvider ?? 
                    throw new ArgumentNullException(nameof(serviceProvider));
                
                System.Diagnostics.Debug.WriteLine("ServiceLocator initialized successfully");
            }
        }

        /// <summary>
        /// Obtiene un servicio del contenedor.
        /// </summary>
        public static T GetService<T>() where T : class
        {
            EnsureInitialized();
            var service = _serviceProvider!.GetService<T>();
            
            if (service == null)
            {
                throw new InvalidOperationException(
                    $"Service of type {typeof(T).Name} is not registered in the container.");
            }
            
            return service;
        }

        /// <summary>
        /// Intenta obtener un servicio del contenedor.
        /// Retorna null si el servicio no está registrado.
        /// </summary>
        public static T? TryGetService<T>() where T : class
        {
            if (!IsInitialized) return null;
            return _serviceProvider?.GetService<T>();
        }

        /// <summary>
        /// Obtiene un servicio del contenedor por su tipo.
        /// </summary>
        public static object GetService(Type serviceType)
        {
            EnsureInitialized();
            var service = _serviceProvider!.GetService(serviceType);
            
            if (service == null)
            {
                throw new InvalidOperationException(
                    $"Service of type {serviceType.Name} is not registered in the container.");
            }
            
            return service;
        }

        /// <summary>
        /// Crea un nuevo scope para resolver servicios Scoped.
        /// IMPORTANTE: Disponer el scope cuando termine su uso.
        /// </summary>
        public static IServiceScope CreateScope()
        {
            EnsureInitialized();
            return _serviceProvider!.CreateScope();
        }

        /// <summary>
        /// Verifica que el ServiceLocator esté inicializado.
        /// </summary>
        private static void EnsureInitialized()
        {
            if (_serviceProvider == null)
            {
                throw new InvalidOperationException(
                    "ServiceLocator has not been initialized. " +
                    "Call ServiceLocator.Initialize(serviceProvider) at application startup.");
            }
        }

        /// <summary>
        /// Resetea el ServiceLocator. Útil para testing.
        /// </summary>
        public static void Reset()
        {
            lock (_lock)
            {
                _serviceProvider = null;
                System.Diagnostics.Debug.WriteLine("ServiceLocator reset");
            }
        }
    }
}
